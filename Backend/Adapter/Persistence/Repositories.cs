namespace Flow;

public class AccountRepository(AppDbContext db) : IAccountRepository
{
    public IQueryable<Account> Accounts => db.Set<Account>().Include(user => user.Role).ThenInclude(role => role.Grants);
    public void Add(Account account) => db.Add(account);
}
public class AuthorizationRepository(AppDbContext db) : IAuthorizationRepository
{
    public IQueryable<Role> Roles => db.Set<Role>().Include(role => role.Grants);
    public void Add(Role role) => db.Add(role);
}
public class FolderRepository(AppDbContext db) : IFolderRepository
{
    public IQueryable<Folder> Folders => db.Set<Folder>();
    public void Add(Folder folder) => db.Add(folder);
    public void Remove(Folder folder) => db.Remove(folder);
}
public class DiagramRepository(AppDbContext db) : IDiagramRepository
{
    public IQueryable<Diagram> Documents => db.Set<Diagram>().Include(doc => doc.Owner).Include(doc => doc.Collaborators).ThenInclude(member => member.User);
    public IQueryable<Snapshot> Versions => db.Set<Snapshot>();
    public void Add(Diagram doc) => db.Add(doc);
    public void Remove(Diagram doc) => db.Remove(doc);
    public void Append(Snapshot snapshot) => db.Add(snapshot);
    public async Task Trim(int id, int last) => await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM diagram_versions WHERE diagram_id={id} AND version_number<={last}");
    public async Task Clean(DateTime cutoff) => await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM diagrams WHERE deleted_at <= {cutoff}");
    // 管理端和用户列表只投影元数据，不把 XML 发送给服务端。
    public IQueryable<Summary> List() => db.Database.SqlQueryRaw<Summary>("""
        SELECT d.id AS Id,d.title AS Title,c.username AS Creator,d.owner_id AS OwnerId,
        u.username AS Owner,d.folder_id AS FolderId,d.current_version AS CurrentVersion,
        d.created_at AS CreatedAt,d.updated_at AS UpdatedAt,d.deleted_at AS DeletedAt,
        CAST(OCTET_LENGTH(v.xml) AS SIGNED) AS Size
        FROM diagrams d JOIN diagram_versions v ON v.diagram_id=d.id AND v.version_number=d.current_version
        JOIN users u ON u.id=d.owner_id JOIN users c ON c.id=d.creator_id
        """);
}
public class SharingRepository(AppDbContext db) : ISharingRepository
{
    public Diagram? ByToken(string token) => db.Set<Diagram>().Include(doc => doc.Owner).SingleOrDefault(doc => doc.Link.Token == token);
    public async Task CountVisit(int id, string token) => await db.Database.ExecuteSqlInterpolatedAsync(
        $"UPDATE diagrams SET share_visit_count=share_visit_count+1 WHERE id={id} AND share_token={token} AND share_revoked_at IS NULL");
}
public class AuditRepository(AppDbContext db) : IAuditRepository
{
    public IQueryable<OperationLog> Logs => db.Set<OperationLog>();
    public void Add(OperationLog entry) => db.Add(entry);
}
