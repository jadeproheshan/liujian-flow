namespace Flow;

public interface ISessionStore
{
    string Start(int id);
    int? Find(string? token);
    void End(string token);
    void Invalidate(int id);
}
public interface IPasswordHasher
{
    string Hash(string password);
    bool Matches(string hash, string password);
}
