using Microsoft.AspNetCore.Mvc;

namespace AviatZayav.Api.Controllers;

/// <summary>Заявления: черновик, отправка на проверку, список, карточка и решение сотрудника.</summary>
[Route("api/v1/applications")]
public class ApplicationsController(Analysis analysis) : PortalController
{
    [HttpGet]
    public object List(int? number, string? state, int? service, DateOnly? date, int page = 1) =>
        ApplicationList(number, state, service, date, page);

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
