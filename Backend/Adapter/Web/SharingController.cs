namespace Flow;

[ApiController, Route("api")]
public class SharingController(SharingService service) : ControllerBase
{
    [HttpGet("share/{id:int}"), Allow(Share)] public object Info(int id) => service.Info(id);
    [HttpPut("share/{id:int}"), Allow(Share), Record("创建链接", "Diagram")] public void Generate(int id, DateTime? expires = null) => service.Generate(id, expires);
    [HttpDelete("share/{id:int}"), Allow(Share), Record("撤销链接", "Diagram")] public void Revoke(int id) => service.Revoke(id);
    [HttpPut("share/{id:int}/member"), Allow(Share), Record("修改协作", "Diagram")] public void Member(int id, MemberInput input) => service.Member(id, input, false);
    [HttpPut("share/{id:int}/transfer"), Allow(Transfer), Record("转交", "Diagram")] public void Give(int id, MemberInput input) => service.Member(id, input, true);
    [HttpGet("visit/{token}"), Public] public Task<object> Visit(string token, bool check = false) => service.Visit(token, check);
}
