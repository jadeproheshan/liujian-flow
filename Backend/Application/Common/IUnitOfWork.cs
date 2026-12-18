namespace Flow;

public interface IUnitOfWork
{
    Task Commit();
    Task Atomic(Func<Task> work);
    Task Lock(int diagramId);
}
