namespace Flow;
public static class Seed
{
    public static async Task Initialize(IServiceProvider services)
    {
        using var scope=services.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        if(db.Set<Role>().Any())return;
        var roles=Enum.GetValues<RoleType>().ToDictionary(name=>name,name=>new Role{Name=name,Grants=Role.Ceiling(name).Select(key=>new Grant{Permission=key}).ToList()});
        db.AddRange(roles.Values);
        var passwords=services.GetRequiredService<IPasswordHasher>();
        foreach(var name in new[]{"admin","alice","bob"})
            db.Add(new Account{Username=name,Role=roles[name=="admin"?RoleType.Admin:RoleType.User],PasswordHash=passwords.Hash(name+"123")});
        await db.Commit();
    }
}
