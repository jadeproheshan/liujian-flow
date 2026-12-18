namespace Flow;

public class FolderService(IFolderRepository store, CurrentUser current)
{
    public IQueryable<Folder> All() => store.Folders.Where(item => item.OwnerId == current.User.Id);
    public void Create(string name) => store.Add(new() { Name = Problem.Name(name, 64), OwnerId = current.User.Id });
    public Folder Get(int id) => All().SingleOrDefault(item => item.Id == id) ?? throw new Problem(404, "文件夹不存在");
    public void Delete(int id) => store.Remove(Get(id));
}
