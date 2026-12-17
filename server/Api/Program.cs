using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

if (string.IsNullOrEmpty(cfg["urls"])) builder.WebHost.UseUrls("http://127.0.0.1:5188");

// Хранилище: SQLite и каталог вложений внутри Storage (по умолчанию Data)
var dir = Path.GetFullPath(cfg["Storage"] ?? "Data");
cfg["Files"] = Path.Combine(dir, "documents");
Directory.CreateDirectory(cfg["Files"]!);

builder.Services.AddDbContext<Database>(options =>
{
#if POSTGRES
    if (cfg.GetConnectionString("Postgres") is string pg) { options.UseNpgsql(pg); return; }
#else
    if (cfg.GetConnectionString("Postgres") != null) throw new InvalidOperationException("Соберите с -p:Postgres=true.");
#endif
    options.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(dir, "aviat.db"),
        ForeignKeys = true
    }.ToString());
});

// Сервисы приложения
builder.Services.AddSingleton<Sessions>();
builder.Services.AddHttpClient<StudentsApi>().ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<GigaChat>().ConfigurePrimaryHttpMessageHandler(sp => GigaChat.Handler(sp.GetRequiredService<IConfiguration>()));
builder.Services.AddScoped<Analysis>();

builder.Services.AddControllers();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddFixedWindowLimiter("login", x => { x.PermitLimit = 30; x.Window = TimeSpan.FromMinutes(1); });
});
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new()
    {
        Title = "AviatZayav — стипендии и материальная помощь",
        Version = "v1",
        Description = """
            REST API системы Permaviat: подача заявлений на академическую и социальную стипендию и материальную помощь,
            решение сотрудника, начисление и выплата.

            **Как начать:** выполните `POST /api/v1/auth/login`, скопируйте `token` из ответа, нажмите **Authorize** и вставьте его.
            Студент входит по email и паролю электронной приёмной, сотрудник — `staff`, бухгалтер — `finance`.

            **Роли:** student — свои заявления и выплаты; staff — рассмотрение заявлений; finance — назначения и выплаты.

            **Ошибки** приходят в виде `{ code, message, field, traceId }`; `traceId` нужен для поиска в журнале сервера.
            """
    });
    o.AddSecurityDefinition("Bearer", new()
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        Description = "Токен из ответа POST /api/v1/auth/login (без слова Bearer). Сессия действует 2 часа."
    });
    o.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Api.xml"), includeControllerXmlComments: true);

    o.DocumentFilter<SwaggerTagOrder>();
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new() { Reference = new() { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>()
    });
});

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Logging.AddFilter("Audit", LogLevel.Information);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Database>();
    db.Database.EnsureCreated();
    if (cfg["SchemaOutput"] is string output)
    {
        File.WriteAllText(output, db.Database.GenerateCreateScript());
        return;
    }
    Seed.Fill(db, cfg["DemoPassword"] ?? "Demo-2026!");
}

app.UseErrorHandling();

// Вне loopback разрешён только HTTPS
app.Use(async (ctx, next) =>
{
    if (!ctx.Request.IsHttps && ctx.Connection.RemoteIpAddress is { } ip && !System.Net.IPAddress.IsLoopback(ip))
        throw new Fault(403, "Требуется HTTPS.");
    await next();
});

app.UseRouting();
app.UseRateLimiter();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();
