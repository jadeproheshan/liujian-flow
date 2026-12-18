namespace Flow;

public interface IAuthorizationRepository
{
    IQueryable<Role> Roles { get; }
    void Add(Role role);
}
