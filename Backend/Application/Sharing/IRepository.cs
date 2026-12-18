namespace Flow;

public interface ISharingRepository
{
    Diagram? ByToken(string token);
    Task CountVisit(int id, string token);
}
