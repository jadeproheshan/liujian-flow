namespace Flow;

public class CurrentUser
{
    public Account? Identity { get; set; }
    public Account User => Identity ?? throw new Problem(401, "请先登录");
}
