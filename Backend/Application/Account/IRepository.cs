namespace Flow;

public interface IAccountRepository
{
    IQueryable<Account> Accounts { get; }
    void Add(Account account);
}
