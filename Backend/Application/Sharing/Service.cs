namespace Flow;

public record MemberInput(string Username, AccessLevel? Level);
public class SharingService(IDiagramRepository docs, ISharingRepository shares, IAccountRepository users, IAuthorizationRepository auth, CurrentUser current)
{
    Diagram Owned(int id, Permission key = Permission.Share)
    {
        var doc = docs.Documents.SingleOrDefault(item => item.Id == id) ?? throw new Problem(404, "流程图不存在");
        doc.Own(current.User, key);
        return doc;
    }
    public object Info(int id)
    {
        var doc = Owned(id);
        return new { doc.Link, doc.Link.State, members = doc.Collaborators.Select(item => new { item.User.Username, item.AccessLevel }) };
    }
    public void Generate(int id, DateTime? expires)
    {
        Problem.Require(expires == null || expires > DateTime.UtcNow, "有效期应晚于现在", 400);
        var doc = Owned(id);
        doc.Link = new() { Token = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_'), ExpiresAt = expires };
    }
    public void Revoke(int id) => Owned(id).Link.Revoke();
    public void Member(int id, MemberInput input, bool transfer)
    {
        var doc = Owned(id, transfer ? Permission.Transfer : Permission.Share);
        var target = users.Accounts.SingleOrDefault(item => item.Username == input.Username) ?? throw new Problem(404, "未找到该用户");
        var member = doc.Collaborators.Find(item => item.UserId == target.Id);
        if (!transfer && input.Level == null) { if (member != null) doc.Collaborators.Remove(member); return; }
        Problem.Require(target.IsEnabled && target.Id != doc.OwnerId && target.Role.Name == RoleType.User, "请选择其他已启用的普通用户", 400);
        if (transfer) { doc.Transfer(target.Id); return; }
        if (member == null) doc.Collaborators.Add(new() { UserId = target.Id, AccessLevel = input.Level!.Value });
        else member.AccessLevel = input.Level!.Value;
    }
    public async Task<object> Visit(string token, bool check)
    {
        var doc = shares.ByToken(token);
        if (doc == null || token != doc.Link.Token || !doc.Active || doc.Link.State != "有效" ||
           !auth.Roles.Single(role => role.Name == RoleType.Guest).Has(Permission.ViewShared))
            throw new Problem(404, "分享已失效或不可访问");
        if (current.Identity?.Role.Name == RoleType.Admin) Problem.Require(current.User.Id == doc.OwnerId);
        if (check) return new { valid = true };
        await shares.CountVisit(doc.Id, token);
        var xml = docs.Versions.Single(item => item.DiagramId == doc.Id && item.VersionNumber == doc.CurrentVersion).Xml;
        return new { doc.Title, xml, editable = false };
    }
}
