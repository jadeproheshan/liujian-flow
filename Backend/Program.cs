var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
services.AddDbContext<AppDbContext>(options => options.UseMySQL(builder.Configuration.GetConnectionString("Flow") ??
    "Server=127.0.0.1;Port=34306;Database=flow;User ID=flow;Password=flow-local"));
services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());
services.AddScoped<IAccountRepository, AccountRepository>();
services.AddScoped<IAuthorizationRepository, AuthorizationRepository>();
services.AddScoped<IDiagramRepository, DiagramRepository>();
services.AddScoped<IFolderRepository, FolderRepository>();
services.AddScoped<ISharingRepository, SharingRepository>();
services.AddScoped<IAuditRepository, AuditRepository>();
services.AddSingleton<IPasswordHasher, Passwords>();
services.AddSingleton<ISessionStore, MemorySessions>();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
services.AddScoped<CurrentUser>();
services.AddScoped<AccountService>();
services.AddScoped<AuthorizationService>();
services.AddScoped<DiagramService>();
services.AddScoped<SharingService>();
services.AddScoped<FolderService>();
services.AddScoped<AuditService>();
services.AddHostedService<Cleanup>();
services.AddControllers(options => options.Filters.Add<TransactionFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(null, false)))
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = _ => new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new { message = "输入格式不正确" }));
var app = builder.Build();
await Seed.Initialize(app.Services);
app.Use(async (context,next) =>
{
    context.Response.Headers["Content-Security-Policy"]="default-src 'self' data: blob:; script-src 'self' 'unsafe-inline' 'unsafe-eval' blob:; style-src 'self' 'unsafe-inline'; connect-src 'self' data: blob:; frame-ancestors 'self'; form-action 'self'";
    context.Response.Headers["Referrer-Policy"]="no-referrer";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
var editor = Path.GetFullPath("../ThirdParty/drawio/src/main/webapp", app.Environment.ContentRootPath);
app.UseStaticFiles(new StaticFileOptions { RequestPath = "/draw", FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(editor), ServeUnknownFileTypes = true });
app.UseRouting();
app.UseMiddleware<Gateway>();
app.MapControllers();
app.Run();
