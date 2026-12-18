namespace Flow;

[ApiController, Route("api/folders")]
public class FolderController(FolderService service) : ControllerBase
{
    [HttpGet] public object All() => service.All();
    [HttpPost, Allow(Create), Record("新建文件夹", "Folder")] public void Add([FromBody] string name) => service.Create(name);
    [HttpPut("{id:int}"), Allow(EditOwn), Record("重命名文件夹", "Folder")] public void Rename(int id, [FromBody] string name) => service.Get(id).Name = Flow.Problem.Name(name, 64);
    [HttpDelete("{id:int}"), Allow(DeleteOwn), Record("删除文件夹", "Folder")] public void Delete(int id) => service.Delete(id);
}
