namespace Flow;

public interface IFolderRepository
{
    IQueryable<Folder> Folders { get; }
    void Add(Folder folder);
    void Remove(Folder folder);
}
