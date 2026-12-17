using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AviatZayav.Api.Controllers;

/// <summary>
/// Общая основа контроллеров api/v1: текущий пользователь и роли, видимость заявлений,
/// история и уведомления, сверка статуса студента.
/// </summary>
[ApiController]
public abstract class PortalController : ControllerBase
{
    protected Database Db => Get<Database>();
    protected Sessions Sessions => Get<Sessions>();
    protected Registry Registry => Get<Registry>();
    protected IConfiguration Config => Get<IConfiguration>();

    T Get<T>() where T : notnull => HttpContext.RequestServices.GetRequiredService<T>();

    protected string Token =>
        Request.Headers.Authorization.ToString() is string s && s.StartsWith("Bearer ") ? s[7..] : "";

    /// <summary>Текущий пользователь; при указании ролей проверяет доступ.</summary>
    protected User Me(params string[] roles)
    {
        var user = Db.Users.Find(Sessions.Read(Token)) ?? throw new Fault(401, "Войдите в систему заново.");
        if (roles.Length > 0 && !roles.Contains(user.Role)) throw new Fault(403, "Недостаточно прав.");
        return user;
    }

    // ---------- Заявления ----------

    protected IQueryable<Request> Visible(User u) =>
        Db.Requests.Include(x => x.Student).Include(x => x.Service)
            .Where(x => u.Role == "staff" ? x.State != "Черновик" : x.StudentId == u.Id);

    protected static object Summary(Request r) => new
    {
        r.Id, r.Created, r.State, r.Message, r.Reason, r.ServiceId, r.Check, r.Version,
        service = r.Service.Title,
        student = r.Student.Name
    };

    protected List<object> ApplicationList(int? number, string? state, int? service, DateOnly? date, int page)
    {
        var data = Visible(Me("staff", "student"));
        if (number.HasValue) data = data.Where(x => x.Id == number);
        if (state != null) data = data.Where(x => x.State == state);
        if (service.HasValue) data = data.Where(x => x.ServiceId == service);
        if (date.HasValue)
        {
            var from = date.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var end = from.AddDays(1);
            data = data.Where(x => x.Created >= from && x.Created < end);
        }
        return data.OrderByDescending(x => x.Id)
            .Skip((Math.Clamp(page, 1, 100000) - 1) * 100).Take(100)
            .AsEnumerable().Select(Summary).ToList();
    }

    protected static void CheckVersion(Request r, int version)
    {
        if (r.Version != version) throw new Fault(409, "Заявление изменилось. Обновите список.");
    }

    /// <summary>Собственное заявление студента, доступное для редактирования.</summary>
    protected Request Own(int id, int version)
    {
        var me = Me("student");
        var r = Db.Requests.SingleOrDefault(x => x.Id == id && x.StudentId == me.Id)
                ?? throw new Fault(404, "Заявление не найдено.");
        CheckVersion(r, version);
        if (r.State is not ("Черновик" or "На доработке")) throw new Fault(409, "Редактирование недоступно.");
        return r;
    }

    protected static string Clean(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 1500) throw new Fault(400, "Введите от 1 до 1500 символов.");
        return text.Trim();
    }

    // ---------- История, уведомления, аудит ----------

    protected void Record(Request r, User actor, string state, string message)
    {
        r.State = state;
        r.Message = message;
        r.Version++;
        Db.History.Add(new History { RequestId = r.Id, Version = r.Version, State = state, Message = message, Check = r.Check });
        Notify(r, state + ". " + message);
        LogAction(r.Id, actor.Id, state);
    }

    protected void Notify(Request r, string text) =>
        Db.Notices.Add(new Notice { RequestId = r.Id, StudentId = r.StudentId, Text = text });

    protected void LogAction(int requestId, int actor, string action) =>
        Db.Audit.Add(new Audit { RequestId = requestId, UserId = actor, Action = action, Trace = HttpContext.TraceIdentifier });

    // ---------- Выплаты ----------

    protected List<object> PaymentList(User u) =>
        Db.Payments.Where(p => u.Role == "finance" || p.Award.Request.StudentId == u.Id)
            .OrderByDescending(p => p.Id)
            .Select(p => (object)new
            {
                p.Id, p.AwardId, p.Award.Amount, p.Period, p.PaidAt,
                student = p.Award.Request.Student.Name,
                service = p.Award.Request.Service.Title,
                state = p.Paid ? "Выплачено" : "Начислено"
            }).ToList();

    // ---------- Файлы ----------

    protected string FilePath(string key) => Path.Combine(Config["Files"]!, key);

    // ---------- Статус студента ----------

    /// <summary>Сверяет статус студента в реестре и сохраняет результат; без подтверждения действие запрещено.</summary>
    protected async Task ConfirmStudent(User u)
    {
        if (string.IsNullOrWhiteSpace(u.ApplicantId)) throw new Fault(409, "Нужна привязка профиля к записи абитуриента.");

        var checkedAt = DateTime.UtcNow;
        var result = await Registry.Lookup(u.ApplicantId);
        var flag = result.Flag;
        var current = Db.Users.Where(x => x.Id == u.Id && x.ApplicantId == u.ApplicantId && (x.CheckedAt == null || x.CheckedAt < checkedAt));

        var changed = flag.HasValue
            ? await current.ExecuteUpdateAsync(s => s
                .SetProperty(x => x.LastAttempt, result.Message)
                .SetProperty(x => x.CheckedAt, checkedAt)
                .SetProperty(x => x.IsStudent, flag))
            : await current.ExecuteUpdateAsync(s => s
                .SetProperty(x => x.LastAttempt, result.Message)
                .SetProperty(x => x.CheckedAt, checkedAt));

        if (changed == 0) throw new Fault(409, "Есть более свежая проверка профиля. Обновите заявку.");
        if (flag != true) throw new Fault(flag == false ? 403 : 503, result.Message);
    }
}
