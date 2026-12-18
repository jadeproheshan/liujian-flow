namespace Flow;

[ApiController, Route("api/docs")]
public class DiagramController(DiagramService service) : ControllerBase
{
    [HttpGet] public object All(string scope = "mine") => service.List(scope);
    [HttpGet("metadata"), Allow(Metadata)] public object Meta() => service.List("admin");
    [HttpGet("{id:int}")] public object Read(int id) => service.Read(id);
    [HttpPost, Allow(Create), Record("新建", "Diagram")] public async Task<object> Add(Draft input) => new { id = HttpContext.Items["created"] = await service.Create(input) };
    [HttpPost("import"), Allow(Create), Record("导入", "Diagram")] public Task<object> Import(Draft input) => Add(input);
    [HttpPatch("{id:int}"), Allow(EditOwn), Record("修改文档", "Diagram")] public void Change(int id, Change input) => service.Change(id, input);
    [HttpPost("{id:int}/copy"), Allow(EditOwn, EditShared), Record("复制", "Diagram")] public async Task<object> Copy(int id) => new { id = await service.Copy(id) };
    [HttpPut("{id:int}"), Allow(EditOwn, EditShared), Record("保存", "Diagram")] public async Task<object> Save(int id, SaveRequest input) => new { version = await service.Save(id, input) };
    [HttpGet("{id:int}/versions"), Allow(EditOwn, EditShared)] public object History(int id) => service.History(id);
    [HttpGet("{id:int}/versions/{number:int}"), Allow(EditOwn, EditShared)] public object Preview(int id, int number) => service.Read(id, number);
    [HttpPost("{id:int}/rollback/{number:int}"), Allow(EditOwn, EditShared), Record("回滚", "Diagram")] public async Task<object> Rollback(int id, int number, SaveRequest input) => new { version = await service.Save(id, input, number) };
    [HttpDelete("{id:int}"), Allow(DeleteOwn), Record("删除", "Diagram")] public void Delete(int id, bool permanent = false, bool confirmed = false) => service.Delete(id, permanent, confirmed);
    [HttpPost("{id:int}/restore"), Allow(Permission.Restore), Record("还原", "Diagram")] public void Restore(int id) => service.Restore(id);
    [HttpPost("{id:int}/export"), Allow(EditOwn, EditShared), Record("导出", "Diagram")] public object Export(int id) { Flow.Problem.Require(service.Get(id).CanEdit(HttpContext.RequestServices.GetRequiredService<CurrentUser>().User)); return service.Read(id); }
}
