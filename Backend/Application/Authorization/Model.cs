namespace Flow;

public enum RoleType { Guest, User, Admin }
public enum Permission { ViewShared, Create, EditOwn, DeleteOwn, Share, Transfer, Restore, EditShared, Users, Roles, Metadata, Logs }
public class Role
{
    public int Id { get; set; }
    public RoleType Name { get; set; }
    public List<Grant> Grants { get; set; } = [];
    public static Permission[] Ceiling(RoleType role) => role switch
    {
        RoleType.Guest => [Permission.ViewShared],
        RoleType.Admin => [Permission.Create, Permission.EditOwn, Permission.DeleteOwn, Permission.Users, Permission.Roles, Permission.Metadata, Permission.Logs],
        _ => [Permission.Create, Permission.EditOwn, Permission.DeleteOwn, Permission.Share, Permission.Transfer, Permission.Restore, Permission.EditShared]
    };
    public bool Has(Permission key) => Ceiling(Name).Contains(key) && Grants.Any(item => item.Permission == key);
}
public class Grant
{
    public int RoleId { get; set; }
    public Permission Permission { get; set; }
}
