namespace Flow;

public interface IAuditRepository
{
    IQueryable<OperationLog> Logs { get; }
    void Add(OperationLog entry);
}
