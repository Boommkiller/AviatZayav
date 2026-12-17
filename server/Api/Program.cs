using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi.Models;
var b=WebApplication.CreateBuilder(args);
var cfg=b.Configuration;
if(string.IsNullOrEmpty(cfg["urls"]))b.WebHost.UseUrls("http://127.0.0.1:5188");
var dir=Path.GetFullPath(cfg["Storage"]??"Data");
cfg["Files"]=Path.Combine(dir,"documents");
Directory.CreateDirectory(cfg["Files"]!);
b.Services.AddDbContext<Database>(options=>{
#if POSTGRES
 if(cfg.GetConnectionString("Postgres") is string pg){options.UseNpgsql(pg);return;}
#else
 if(cfg.GetConnectionString("Postgres")!=null)throw new InvalidOperationException("Соберите с -p:Postgres=true.");
#endif
 options.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder{DataSource=Path.Combine(dir,"aviat.db"),ForeignKeys=true}.ToString());
});
b.Services.AddSingleton<Sessions>();
b.Services.AddHttpClient<Registry>().ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false});
b.Services.AddHttpClient<Analysis>().ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false});
b.Services.AddControllers();
b.Services.AddRateLimiter(o=>{o.RejectionStatusCode=429;o.AddFixedWindowLimiter("login",x=>{x.PermitLimit=30;x.Window=TimeSpan.FromMinutes(1);});});
b.Services.AddSwaggerGen(o=>{
 o.SwaggerDoc("v1",new(){Title="AviatZayav",Version="v1"});
 o.AddSecurityDefinition("Bearer",new(){Type=SecuritySchemeType.Http,Scheme="bearer"});
 o.AddSecurityRequirement(new OpenApiSecurityRequirement{[new(){Reference=new(){Type=ReferenceType.SecurityScheme,Id="Bearer"}}]=Array.Empty<string>()});
});
b.Logging.ClearProviders();b.Logging.AddSimpleConsole();b.Logging.SetMinimumLevel(LogLevel.Warning);b.Logging.AddFilter("Audit",LogLevel.Information);
var app=b.Build();
using(var scope=app.Services.CreateScope()){
 var db=scope.ServiceProvider.GetRequiredService<Database>();
 db.Database.EnsureCreated();
 if(cfg["SchemaOutput"] is string output){File.WriteAllText(output,db.Database.GenerateCreateScript());return;}
 Seed.Fill(db,cfg["DemoPassword"]??"Demo-2026!");
}
app.UseDiagnostics();
app.Use(async (ctx,next)=>{
 if(!ctx.Request.IsHttps&&ctx.Connection.RemoteIpAddress is {} ip&&!System.Net.IPAddress.IsLoopback(ip))throw new Fault(403,"Требуется HTTPS.");
 await next();
});
app.UseRouting();app.UseRateLimiter();app.UseSwagger();app.UseSwaggerUI();app.MapControllers();app.Run();
