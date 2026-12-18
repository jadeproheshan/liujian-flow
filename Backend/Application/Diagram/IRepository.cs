namespace Flow;

public interface IDiagramRepository
{
    IQueryable<Diagram> Documents { get; }
    IQueryable<Snapshot> Versions { get; }
    IQueryable<Summary> List();
    void Add(Diagram doc);
    void Append(Snapshot snapshot);
    Task Trim(int id, int last);
    void Remove(Diagram doc);
    Task Clean(DateTime cutoff);
}
