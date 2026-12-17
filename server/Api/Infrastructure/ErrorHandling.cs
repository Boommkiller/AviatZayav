using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace AviatZayav.Api.Infrastructure;

/// <summary>Единый формат ошибок {code, message, field, traceId} и журнал запросов.</summary>
public static class ErrorHandling
{
    public static void UseErrorHandling(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Audit");

        app.Use(async (ctx, next) =>
        {
            var trace = ctx.TraceIdentifier;
            ctx.Response.Headers["X-Trace-Id"] = trace;
            try
            {
                await next();
            }
            catch (Exception e) when (!ctx.Response.HasStarted)
            {
                var (status, message) = e switch
                {
                    Fault f => (f.Status, f.Message),
                    BadHttpRequestException bad => (bad.StatusCode, "Неверный формат запроса."),
                    DbUpdateConcurrencyException => (409, "Данные уже изменены. Обновите список."),
                    DbUpdateException d when d.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteErrorCode: 19 }
                                          || d.InnerException is DbException { SqlState: "23505" } => (409, "Запись уже существует."),
                    DbException or DbUpdateException => (503, "Хранилище недоступно. Повторите позже."),
                    _ => (500, "Операция не выполнена. Сообщите номер запроса сотруднику.")
                };
                logger.LogWarning("Failure {Trace} {Type}", trace, e.GetType().Name);
                ctx.Response.StatusCode = status;
                await ctx.Response.WriteAsJsonAsync(new { code = status, message, field = "", traceId = trace });
            }
            finally
            {
                logger.LogInformation("Trace {Trace} {Method} {Route} {Status}", trace, ctx.Request.Method,
                    (ctx.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText, ctx.Response.StatusCode);
            }
        });
    }
}
