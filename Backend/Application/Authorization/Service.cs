namespace Flow;

public class AuthorizationService(IAuthorizationRepository store)
{
    public object All() => store.Roles.ToList().Select(role => new { role.Id, role.Name, ceiling = Role.Ceiling(role.Name), permissions = role.Grants.Select(item => item.Permission) });
    public void Update(int id, Permission[] keys)
    {
        var role = store.Roles.Single(item => item.Id == id);
        Problem.Require(keys.All(Role.Ceiling(role.Name).Contains), "超出角色权限上限");
        if (role.Name == RoleType.Admin) Problem.Require(keys.Contains(Permission.Users) && keys.Contains(Permission.Roles), "基础管理权限不可移除");
        role.Grants.RemoveAll(item => !keys.Contains(item.Permission));
        foreach (var key in keys.Distinct().Where(key => !role.Has(key))) role.Grants.Add(new() { Permission = key });
    }
}
