namespace Flow;

[ApiController, Route("api/logs"), Allow(Logs)]
public class AuditController(AuditService service) : ControllerBase
{
    [HttpGet] public object All() => service.All();
}
