namespace Flow;

[ApiController, Route("api")]
public class AccountController(AccountService service, CurrentUser current, ISessionStore sessions) : ControllerBase
{
    [HttpPost("login"), Public, Record("登录", "Account")]
    public object Login(Credentials input)
    {
        Response.Cookies.Append("flow", service.Login(input), new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = Request.IsHttps });
        return Me();
    }
    [HttpGet("me")] public object Me() => AccountService.Profile(current.User);
    [HttpPost("logout"), Record("登出", "Account")] public void Logout() { sessions.End(Request.Cookies["flow"]!); Response.Cookies.Delete("flow"); }
    [HttpPost("password"), Record("修改密码", "Account")] public void Password(PasswordChange input) => service.ChangePassword(input.OldPassword, input.Password);
    [HttpGet("users"), Allow(Users)] public object All() => service.All();
    [HttpPost("users"), Allow(Users), Record("新增用户", "Account")] public void CreateUser(Credentials input) => service.Create(input);
    [HttpPatch("users/{id:int}"), Allow(Users), Record("修改账号", "Account")] public void Update(int id, UserChange input) => service.Update(id, input);
}
