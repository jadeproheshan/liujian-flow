namespace Flow;

public class ShareLink
{
    public string? Token { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public ulong VisitCount { get; set; }
    public string State => Token == null ? "未分享" : RevokedAt != null ? "已撤销" : ExpiresAt <= DateTime.UtcNow ? "已过期" : "有效";
    public void Revoke() { if (Token != null) RevokedAt ??= DateTime.UtcNow; }
}
public enum AccessLevel { View, Edit }
public class Collaborator
{
    public int DiagramId { get; set; }
    public int UserId { get; set; }
    public Account User { get; set; } = null!;
    public AccessLevel AccessLevel { get; set; }
}
