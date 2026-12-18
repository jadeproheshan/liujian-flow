global using Microsoft.EntityFrameworkCore;
namespace Flow;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        Schema.Configure(model);
    }
    public async Task Commit() => await SaveChangesAsync();
    // 先锁定文档，再读取版本、归属和共享关系，避免两个写入请求都通过检查。
    public async Task Lock(int diagramId) => await Database.ExecuteSqlInterpolatedAsync(
        $"SELECT id FROM diagrams WHERE id={diagramId} FOR UPDATE");
    public async Task Atomic(Func<Task> work)
    {
        await using var transaction = await Database.BeginTransactionAsync();
        await work();
        await Commit();
        await transaction.CommitAsync();
    }
}
