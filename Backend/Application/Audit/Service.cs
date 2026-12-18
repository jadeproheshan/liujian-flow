namespace Flow;

public class AuditService(IAuditRepository audit, IAccountRepository accounts)
{
    public object All() => from entry in audit.Logs.OrderByDescending(item => item.Id)
                           join actor in accounts.Accounts on entry.OperatorId equals actor.Id into users
                           from actor in users.DefaultIfEmpty()
                           select new { entry.Id, entry.Action, entry.IsSuccess, entry.CreatedAt, entry.TargetId, entry.TargetType, username = actor == null ? "未知" : actor.Username };
}
