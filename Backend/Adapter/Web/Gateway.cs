global using Microsoft.AspNetCore.Mvc;
global using static Flow.Permission;
namespace Flow;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class AllowAttribute(params Permission[] keys) : Attribute
{
    public Permission[] Keys => keys;
}
[AttributeUsage(AttributeTargets.Method)]
public class PublicAttribute : Attribute;
[AttributeUsage(AttributeTargets.Method)]
public class RecordAttribute(string action, string target) : Attribute
{
    public string Action => action;
    public string Target => target;
}
public class Gateway(RequestDelegate next, ILogger<Gateway> logger)
{
    public async Task Invoke(HttpContext context, ISessionStore sessions, IAccountRepository accounts, CurrentUser current)
    {
        context.Response.Headers.CacheControl = "no-store";
        var endpoint = context.GetEndpoint();
        var audit = endpoint?.Metadata.GetMetadata<RecordAttribute>();
        var id = int.TryParse(context.Request.RouteValues["id"]?.ToString(), out var number) ? number : (int?)null;
        try
        {
            if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method) && context.Request.Headers["X-Flow"] != "1") throw new Problem(403, "无效请求");
            if (sessions.Find(context.Request.Cookies["flow"]) is int actor)
                current.Identity = accounts.Accounts.SingleOrDefault(item => item.Id == actor && item.IsEnabled);
            if (endpoint?.Metadata.GetMetadata<PublicAttribute>() == null)
            {
                var user = current.User;
                var allow = endpoint?.Metadata.GetMetadata<AllowAttribute>();
                if (allow != null) Problem.Require(allow.Keys.Any(user.Has));
            }
            await next(context);
        }
        catch (Exception error) when (!context.Response.HasStarted)
        {
            var failure = error switch
            {
                Problem known => known,
                DbUpdateConcurrencyException => new Problem(409, "数据已更新，请刷新后重试"),
                DbUpdateException => new Problem(400, "保存失败，请检查是否重名或关联数据已变更"),
                _ => new Problem(500, "操作失败，请稍后重试")
            };
            if (error is not Problem) logger.LogError(error, "操作未能完成");
            if (audit != null)
            {
                using var scope = context.RequestServices.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Add(new OperationLog { Action = audit.Action, TargetType = audit.Target, TargetId = id, OperatorId = current.Identity?.Id });
                await db.Commit();
            }
            context.Response.StatusCode = failure.Status;
            await context.Response.WriteAsJsonAsync(new { message = failure.Message, version = (error as VersionConflict)?.Version });
        }
    }
}
// 在序列化响应前提交业务变更与成功日志，异常由外层统一处理。
public class TransactionFilter(IUnitOfWork unit, IAuditRepository logs, CurrentUser current) : Microsoft.AspNetCore.Mvc.Filters.IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context, Microsoft.AspNetCore.Mvc.Filters.ActionExecutionDelegate next)
    {
        var record = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<RecordAttribute>();
        if (record == null) { await next(); return; }
        await unit.Atomic(async () =>
        {
            var id = context.ActionArguments.TryGetValue("id", out var value) ? value as int? : null;
            if (record.Target == "Diagram" && id != null && record.Action is not ("保存" or "回滚")) await unit.Lock(id.Value);
            var result = await next();
            if (result.Exception != null) throw result.Exception;
            logs.Add(new()
            {
                OperatorId = current.Identity?.Id,
                Action = record.Action,
                TargetType = record.Target,
                TargetId = context.HttpContext.Items["created"] as int? ?? id,
                IsSuccess = true
            });
        });
    }
}
