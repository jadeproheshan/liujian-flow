var builder=WebApplication.CreateBuilder(args);
var services=builder.Services;
services.AddDbContext<AppDbContext>(options=>options.UseMySQL(builder.Configuration.GetConnectionString("Flow")??
    "Server=127.0.0.1;Port=34306;Database=flow;User ID=flow;Password=flow-local"));
services.AddScoped<IUnitOfWork>(provider=>provider.GetRequiredService<AppDbContext>());
services.AddScoped<IAccountRepository,AccountRepository>();
services.AddScoped<IAuthorizationRepository,AuthorizationRepository>();
services.AddScoped<IDiagramRepository,DiagramRepository>();
services.AddScoped<IFolderRepository,FolderRepository>();
services.AddScoped<ISharingRepository,SharingRepository>();
services.AddScoped<IAuditRepository,AuditRepository>();
services.AddSingleton<IPasswordHasher,Passwords>();
services.AddSingleton<ISessionStore,MemorySessions>();
var app=builder.Build();
await Seed.Initialize(app.Services);
app.Run();
