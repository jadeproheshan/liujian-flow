namespace Flow;

public class DiagramService(IDiagramRepository store, IFolderRepository folders, CurrentUser current, IUnitOfWork unit, IAccountRepository accounts)
{
    Account Actor => current.User;
    public object List(string scope)
    {
        var actor = Actor;
        var cutoff = DateTime.UtcNow.AddDays(-30);
        var query = store.List();
        if (scope == "admin") Problem.Require(actor.Has(Permission.Metadata));
        else if (scope == "shared")
        {
            Problem.Require(actor.Role.Name == RoleType.User);
            var ids = store.Documents.Where(doc => doc.Owner.IsEnabled && doc.Collaborators.Any(member => member.UserId == actor.Id)).Select(doc => doc.Id);
            query = query.Where(item => item.DeletedAt == null && ids.Contains(item.Id));
        }
        else if (scope == "trash") query = query.Where(item => item.OwnerId == actor.Id && item.DeletedAt > cutoff);
        else query = query.Where(item => item.OwnerId == actor.Id && item.DeletedAt == null);
        var list = query.ToList();
        if (scope == "admin") return list;
        var editable = actor.Has(Permission.EditShared) ? store.Documents.Where(doc => doc.Collaborators.Any(member => member.UserId == actor.Id && member.AccessLevel == AccessLevel.Edit)).Select(doc => doc.Id).ToHashSet() : [];
        return list.Select(item => new { item.Id, item.Title, item.Owner, item.OwnerId, item.FolderId, item.CreatedAt, item.UpdatedAt, item.DeletedAt, item.CurrentVersion, item.Size, editable = item.OwnerId == actor.Id ? actor.Has(Permission.EditOwn) : editable.Contains(item.Id) });
    }
    public Diagram Get(int id) => store.Documents.SingleOrDefault(doc => doc.Id == id) ?? throw new Problem(404, "流程图不存在");
    void CheckFolder(int? folder)
    {
        if (folder != null) Problem.Require(folders.Folders.Any(item => item.Id == folder && item.OwnerId == Actor.Id), "文件夹不存在", 404);
    }
    static void CheckSize(string xml) => Problem.Require(!string.IsNullOrEmpty(xml) && System.Text.Encoding.UTF8.GetByteCount(xml) <= 5242880, "图内容为空或超过 5 MB", 400);
    public async Task<int> Create(Draft input)
    {
        CheckFolder(input.FolderId);
        var xml = input.Xml ?? """<mxGraphModel><root><mxCell id="0"/><mxCell id="1" parent="0"/></root></mxGraphModel>""";
        CheckSize(xml);
        var doc = new Diagram { Title = Problem.Name(input.Title), OwnerId = Actor.Id, CreatorId = Actor.Id, FolderId = input.FolderId };
        store.Add(doc);
        await unit.Commit();
        store.Append(new() { DiagramId = doc.Id, VersionNumber = 1, CreatedBy = Actor.Id, Xml = xml });
        return doc.Id;
    }
    Snapshot Version(int id, int number) => store.Versions.SingleOrDefault(item => item.DiagramId == id && item.VersionNumber == number) ?? throw new Problem(404, "版本不存在或已淘汰");
    public object Read(int id, int? version = null)
    {
        var doc = Get(id);
        Problem.Require(version == null ? doc.CanView(Actor) : doc.CanEdit(Actor));
        return new { doc.Title, doc.CurrentVersion, editable = doc.CanEdit(Actor), Version(id, version ?? doc.CurrentVersion).Xml };
    }
    public object History(int id)
    {
        Problem.Require(Get(id).CanEdit(Actor));
        return from version in store.Versions
               where version.DiagramId == id
               join actor in accounts.Accounts on version.CreatedBy equals actor.Id
               orderby version.VersionNumber descending
               select new { version.VersionNumber, version.CreatedAt, actor.Username };
    }
    public async Task<int> Save(int id, SaveRequest input, int? rollback = null)
    {
        await unit.Lock(id);
        var doc = Get(id);
        Problem.Require(doc.CanEdit(Actor));
        if (doc.CurrentVersion != input.BaseVersion) throw new VersionConflict(doc.CurrentVersion);
        var xml = rollback == null ? input.Xml : Version(id, rollback.Value).Xml;
        CheckSize(xml);
        doc.UpdatedAt = DateTime.UtcNow;
        doc.CurrentVersion++;
        store.Append(new() { DiagramId = id, VersionNumber = doc.CurrentVersion, CreatedBy = Actor.Id, Xml = xml });
        if (doc.CurrentVersion > 20) await store.Trim(id, doc.CurrentVersion - 20);
        return doc.CurrentVersion;
    }
    public Task<int> Copy(int id)
    {
        var doc = Get(id);
        Problem.Require(doc.CanEdit(Actor) && Actor.Has(Permission.Create));
        return Create(new(doc.Title[..Math.Min(doc.Title.Length, 122)] + " - 副本", null, Version(id, doc.CurrentVersion).Xml));
    }
    public void Change(int id, Change input)
    {
        var doc = Get(id);
        doc.Own(Actor, Permission.EditOwn);
        if (input.Title != null) doc.Title = Problem.Name(input.Title);
        else { CheckFolder(input.FolderId); doc.FolderId = input.FolderId; }
        doc.UpdatedAt = DateTime.UtcNow;
    }
    public void Delete(int id, bool permanent, bool confirmed)
    {
        var doc = Get(id);
        Problem.Require(doc.OwnerId == Actor.Id && Actor.Has(Permission.DeleteOwn));
        if (!permanent) { doc.Own(Actor, Permission.DeleteOwn); doc.Trash(); return; }
        Problem.Require(confirmed && doc.DeletedAt != null, "请再次确认彻底删除", 400);
        store.Remove(doc);
    }
    public void Restore(int id)
    {
        var doc = Get(id);
        Problem.Require(Actor.Id == doc.OwnerId && Actor.Has(Permission.Restore) && doc.DeletedAt > DateTime.UtcNow.AddDays(-30));
        doc.DeletedAt = null;
    }
}
public class VersionConflict(int version) : Problem(409, "此图已被其他人保存")
{
    public int Version => version;
}
