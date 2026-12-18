namespace Flow;

public static class Seed
{
    public static async Task Initialize(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        // 驱动可能丢弃列上的字符集声明，核对实际建表结果。
        var collation = db.Database.SqlQueryRaw<string>("SELECT COLLATION_NAME AS Value FROM information_schema.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='diagrams' AND COLUMN_NAME='share_token'").ToList().Single();
        if (collation != "ascii_bin") await db.Database.ExecuteSqlRawAsync("ALTER TABLE diagrams MODIFY share_token VARCHAR(43) CHARACTER SET ascii COLLATE ascii_bin NULL");
        if (db.Set<Role>().Any()) return;
        var roles = Enum.GetValues<RoleType>().ToDictionary(name => name, name => new Role { Name = name, Grants = Role.Ceiling(name).Select(key => new Grant { Permission = key }).ToList() });
        db.AddRange(roles.Values);
        var passwords = services.GetRequiredService<IPasswordHasher>();
        foreach (var name in new[] { "admin", "alice", "bob" })
            db.Add(new Account { Username = name, Role = roles[name == "admin" ? RoleType.Admin : RoleType.User], PasswordHash = passwords.Hash(name + "123") });
        await db.Commit();
    }
}
