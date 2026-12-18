namespace Flow;

[ApiController, Route("api/roles"), Allow(Roles)]
public class AuthorizationController(AuthorizationService service) : ControllerBase
{
    [HttpGet] public object All() => service.All();
    [HttpPut("{id:int}"), Record("角色授权", "Role")] public void Update(int id, Permission[] keys) => service.Update(id, keys);
}
