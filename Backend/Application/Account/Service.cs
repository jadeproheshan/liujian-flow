namespace Flow;

public record PasswordChange(string OldPassword, string Password);
public record Credentials(string Username, string Password);
public record UserChange(bool? Enabled, string? Password, RoleType? Role);
public class AccountService(IAccountRepository accounts, IAuthorizationRepository roles, IPasswordHasher passwords, ISessionStore sessions, CurrentUser current)
{
    public static object Profile(Account actor) => new { actor.Id, actor.Username, role = actor.Role.Name, permissions = actor.Role.Grants.Select(item => item.Permission), actor.IsEnabled };
    public string Login(Credentials input)
    {
        var actor = accounts.Accounts.SingleOrDefault(item => item.Username == input.Username);
        if (actor == null || !actor.IsEnabled || !passwords.Matches(actor.PasswordHash, input.Password)) throw new Problem(401, "用户名或密码错误，或账号已停用");
        current.Identity = actor;
        return sessions.Start(actor.Id);
    }
    string Hash(string password)
    {
        Problem.Require(password.Length is >= 6 and <= 128, "密码长度应为 6 到 128 位", 400);
        return passwords.Hash(password);
    }
    public void ChangePassword(string oldPassword, string password)
    {
        var actor = current.User;
        Problem.Require(passwords.Matches(actor.PasswordHash, oldPassword), "原密码不正确", 400);
        actor.PasswordHash = Hash(password);
        sessions.Invalidate(actor.Id);
    }
    public object All() => accounts.Accounts.ToList().Select(Profile);
    public void Create(Credentials input) => accounts.Add(new() { Username = Problem.Name(input.Username, 32), PasswordHash = Hash(input.Password), Role = roles.Roles.Single(item => item.Name == RoleType.User) });
    public void Update(int id, UserChange change)
    {
        var actor = accounts.Accounts.SingleOrDefault(item => item.Id == id) ?? throw new Problem(404, "账号不存在");
        Problem.Require(id != current.User.Id, "不能在这里修改自己的账号");
        if (change.Enabled is bool enabled) actor.IsEnabled = enabled;
        if (change.Password != null) actor.PasswordHash = Hash(change.Password);
        if (change.Role is RoleType role)
        {
            Problem.Require(current.User.Has(Permission.Roles) && role is RoleType.Admin or RoleType.User);
            actor.Role = roles.Roles.Single(item => item.Name == role);
        }
        sessions.Invalidate(id);
    }
}
