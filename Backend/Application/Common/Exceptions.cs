global using Flow;
namespace Flow;

public class Problem(int status, string message) : Exception(message)
{
    public int Status => status;
    public static void Require(bool allowed, string message = "没有操作权限", int status = 403)
    {
        if (!allowed) throw new Problem(status, message);
    }
    public static string Name(string? value, int max = 128)
    {
        var name = value?.Trim() ?? "";
        Require(name.Length > 0 && name.Length <= max, $"名称长度应为 1 到 {max} 个字符", 400);
        return name;
    }
}
