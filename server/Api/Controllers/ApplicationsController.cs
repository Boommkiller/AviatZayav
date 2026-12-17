using Microsoft.AspNetCore.Mvc;

namespace AviatZayav.Api.Controllers;

/// <summary>Заявления: создание черновика, отправка на проверку, список, карточка с историей и решение сотрудника.</summary>
[Tags("Заявления")]
[Route("api/v1/applications")]
public class ApplicationsController(Analysis analysis) : PortalController
{
    /// <summary>Список заявлений с фильтрами (по 100 на страницу).</summary>
    /// <remarks>Студент видит только свои заявления, сотрудник — все, кроме черновиков.</remarks>
    /// <param name="number">Номер заявления.</param>
    /// <param name="state">Статус: Черновик, На доработке, На рассмотрении, Одобрено, Отклонено.</param>
    /// <param name="service">Номер услуги: 1, 2 или 3.</param>
    /// <param name="date">Дата подачи (ГГГГ-ММ-ДД).</param>
    /// <param name="page">Номер страницы, с 1.</param>
    /// <response code="200">Заявления, новые сверху.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="403">Недостаточно прав (доступно: student, staff).</response>
    [HttpGet]
    public object List(int? number, string? state, int? service, DateOnly? date, int page = 1) =>
        ApplicationList(number, state, service, date, page);

    /// <summary>Карточка заявления: данные, история статусов, вложения и оценки студента.</summary>
    /// <param name="id">Номер заявления.</param>
    /// <response code="200">Карточка заявления.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="404">Заявление не найдено или недоступно.</response>
    [HttpGet("{id:int}")]
    public object Detail(int id)
    {
        var u = Me("staff", "student");
        var row = Visible(u).SingleOrDefault(x => x.Id == id) ?? throw new Fault(404, "Заявление не найдено.");
        return new
        {
            item = Summary(row),
            history = Db.History.Where(h => h.RequestId == id).OrderBy(h => h.Id).ToList(),
            files = Db.Files.Where(x => x.RequestId == id).OrderByDescending(x => x.Version).ToList(),
            grades = Db.Grades.Where(g => g.StudentId == row.StudentId)
                .Select(g => new { g.Mark, g.Lesson.Subject, g.Lesson.Semester }).ToList()
        };
    }

    /// <summary>Создать черновик заявления (только студент).</summary>
    /// <remarks>Для социальной стипендии первая строка основания — «Категория: …» (одна из категорий бланка). Для материальной помощи основание — причина обращения, она попадёт в бланк.</remarks>
    /// <param name="input">Услуга и основание (до 1500 символов). Поле version не нужно.</param>
    /// <response code="200">Черновик создан: id и version — их нужно передавать в следующих запросах.</response>
    /// <response code="400">Не выбрана услуга или пустое основание.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="403">Недостаточно прав (доступно: student).</response>
    [HttpPost]
    public object Create(DraftForm input)
    {
        var u = Me("student");
        if (Db.Services.Find(input.ServiceId) == null) throw new Fault(400, "Выберите услугу.");
        var r = new Request { StudentId = u.Id, ServiceId = input.ServiceId, Reason = Clean(input.Reason) };
        Db.Add(r);
        Db.SaveChanges();
        return new { r.Id, r.Version };
    }

    /// <summary>Изменить основание в черновике или заявлении на доработке.</summary>
    /// <param name="id">Номер заявления.</param>
    /// <param name="input">Та же услуга, новое основание и текущая version.</param>
    /// <response code="200">Сохранено, возвращена новая version.</response>
    /// <response code="400">Нельзя сменить услугу или пустое основание.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="404">Заявление не найдено.</response>
    /// <response code="409">Version устарела или заявление уже не редактируется.</response>
    [HttpPatch("{id:int}")]
    public object Edit(int id, DraftForm input)
    {
        var r = Own(id, input.Version);
        if (input.ServiceId != r.ServiceId) throw new Fault(400, "Изменение вида услуги недоступно.");
        r.Reason = Clean(input.Reason);
        r.Version++;
        Db.SaveChanges();
        return new { r.Id, r.Version };
    }

    /// <summary>Отправить заявление на проверку.</summary>
    /// <remarks>Сервер перепроверяет статус студента в API приёмной. Академическая стипендия уходит сотруднику для сверки по ведомости. Для социальной стипендии и материальной помощи последний скан проверяет GigaChat: при ошибке оформления (нет подписи, категории, причины, не тот бланк) заявление возвращается на доработку, иначе уходит сотруднику. Без файла — сразу на доработку.</remarks>
    /// <param name="id">Номер заявления.</param>
    /// <param name="form">Текущая version заявления.</param>
    /// <response code="200">Результат: state (На рассмотрении / На доработке), check (вид проверки) и message (пояснение).</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="403">Статус студента не подтверждён в электронной приёмной.</response>
    /// <response code="404">Заявление не найдено.</response>
    /// <response code="409">Version устарела или заявление уже отправлено.</response>
    /// <response code="503">API электронной приёмной недоступен.</response>
    [HttpPost("{id:int}/submit")]
    public async Task<object> Submit(int id, VersionForm form)
    {
        var r = Own(id, form.Version);
        var u = Me("student");
        await ConfirmStudent(u);

        RouteResult route;
        if (r.ServiceId == 1)
        {
            var lessons = Db.Lessons.Where(x => x.GroupId == u.GroupId && x.Semester == 1);
            bool good = lessons.Any() && lessons.All(l => Db.Grades.Any(g => g.StudentId == u.Id && g.LessonId == l.Id && g.Mark >= 4));
            route = good
                ? new("Ведомость сверена", "Оценки подтверждены. Ожидается решение сотрудника.")
                : new("Ручная проверка", "Сотрудник сверит оценки по ведомости.");
        }
        else
        {
            var doc = Db.Files.Where(x => x.RequestId == id).OrderByDescending(x => x.Version).FirstOrDefault();
            route = doc == null
                ? new("Нет файла", "Приложите документ по требованиям услуги.", true)
                : Rules.Document(r.ServiceId, u.Name, await analysis.Read(FilePath(doc.StorageKey), doc.Mime));
        }

        r.Check = route.Mode;
        Record(r, u, route.Fix ? "На доработке" : "На рассмотрении", route.Text);
        await Db.SaveChangesAsync();
        return new { r.Id, r.Version, r.State, r.Message, r.Check };
    }

    /// <summary>Решение сотрудника по заявлению «На рассмотрении».</summary>
    /// <remarks>state: Одобрено, Отклонено или На доработке; comment обязателен. При одобрении нужны amount (до 2 знаков после запятой) и период start–end; для материальной помощи это разовая выплата на дату start. Одобрение создаёт назначение для бухгалтера.</remarks>
    /// <param name="id">Номер заявления.</param>
    /// <param name="form">Решение, комментарий, сумма, период и текущая version.</param>
    /// <response code="200">Решение сохранено.</response>
    /// <response code="400">Неверная сумма или период.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="403">Недостаточно прав (доступно: staff).</response>
    /// <response code="404">Заявление не найдено.</response>
    /// <response code="409">Version устарела или переход недоступен.</response>
    [HttpPost("{id:int}/decision")]
    public async Task<object> Decide(int id, DecisionForm form)
    {
        var u = Me("staff");
        var r = Visible(u).SingleOrDefault(x => x.Id == id) ?? throw new Fault(404, "Нет обращения.");
        CheckVersion(r, form.Version);
        if (r.State != "На рассмотрении" || form.State is not ("Одобрено" or "Отклонено" or "На доработке"))
            throw new Fault(409, "Переход недоступен.");

        var comment = Clean(form.Comment);
        if (form.State == "Одобрено")
        {
            if (form.Amount is <= 0 or > 9999999 || decimal.Round(form.Amount, 2) != form.Amount ||
                form.Start == default || form.End < form.Start)
                throw new Fault(400, "Проверьте сумму и период.");
            await ConfirmStudent(r.Student);
            Db.Add(new Award { RequestId = r.Id, Amount = form.Amount, Start = form.Start, End = r.ServiceId == 3 ? form.Start : form.End });
        }

        Record(r, u, form.State, comment);
        await Db.SaveChangesAsync();
        return new { r.State, r.Version };
    }
}
