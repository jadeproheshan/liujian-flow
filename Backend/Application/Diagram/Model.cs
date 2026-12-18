namespace Flow;

public class Diagram
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public int OwnerId { get; set; }
    public Account Owner { get; set; } = null!;
    public int CreatorId { get; set; }
    public Account Creator { get; set; } = null!;
    public int? FolderId { get; set; }
    public int CurrentVersion { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }
    public ShareLink Link { get; set; } = new();
    public List<Collaborator> Collaborators { get; set; } = [];
    public bool Active => DeletedAt == null && Owner.IsEnabled;
    public bool CanEdit(Account user) => Active && (user.Id == OwnerId ? user.Has(Permission.EditOwn) :
        user.Has(Permission.EditShared) && Collaborators.Any(item => item.UserId == user.Id && item.AccessLevel == AccessLevel.Edit));
    public bool CanView(Account user) => Active && (user.Id == OwnerId ||
        user.Role.Name == RoleType.User && Collaborators.Any(item => item.UserId == user.Id));
    public void Own(Account user, Permission key) => Problem.Require(Active && OwnerId == user.Id && user.Has(key));
    public void Trash()
    {
        DeletedAt = DateTime.UtcNow;
        Link.Revoke();
    }
    public void Transfer(int recipient)
    {
        // 原所有者仍能编辑，但不再具备任何所有者特权。
        Collaborators.RemoveAll(item => item.UserId == recipient);
        Collaborators.Add(new() { UserId = OwnerId, AccessLevel = AccessLevel.Edit });
        OwnerId = recipient;
        FolderId = null;
    }
}
public class Snapshot
{
    public int DiagramId { get; set; }
    public int VersionNumber { get; set; }
    public string Xml { get; set; } = "";
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
