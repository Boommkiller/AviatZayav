using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AviatZayav.Api.Infrastructure;

/// <summary>
/// Начальное наполнение базы: сотрудник, бухгалтер и справочник услуг.
/// Студентов в базе не создаём: они входят через API электронной приёмной.
/// </summary>
static class Seed
{
    public static void Fill(Database db, string password)
    {
        RemoveLocalStudents(db);
        Services(db);
        if (db.Users.Any(x => x.Role != "student")) return;

        void Add(string login, string name, string role)
        {
            var u = new User { Login = login, Name = name, Role = role };
            u.Hash = new PasswordHasher<User>().HashPassword(u, password);
            db.Add(u);
        }

        Add("staff", "Соколова Елена Андреевна", "staff");
        Add("finance", "Крылов Олег Петрович", "finance");

        db.SaveChanges();
    }

    /// <summary>Справочник услуг; тексты требований обновляются и в существующей базе.</summary>
    static void Services(Database db)
    {
        var items = new[]
        {
            new Service { Id = 1, Title = "Академическая стипендия", Requirement = "Сотрудник сверит итоговые оценки за семестр по ведомости." },
            new Service { Id = 2, Title = "Социальная стипендия", Requirement = "Выберите категорию, скачайте бланк заявления, подпишите его и приложите скан. Подтверждающие документы передайте в учебную часть." },
            new Service { Id = 3, Title = "Материальная помощь", Requirement = "Укажите причину, скачайте бланк заявления, подпишите его и приложите скан." }
        };
        foreach (var item in items)
        {
            var current = db.Services.Find(item.Id);
            if (current == null) db.Services.Add(item);
            else { current.Title = item.Title; current.Requirement = item.Requirement; }
        }
        db.SaveChanges();
    }

    /// <summary>
    /// Удаляет демонстрационных студентов с локальным паролем (student, other, applicant)
    /// вместе с их заявлениями из баз, созданных прежними версиями.
    /// </summary>
    static void RemoveLocalStudents(Database db)
    {
        var ids = db.Users.Where(x => x.Role == "student" && x.Hash != "").Select(x => x.Id).ToList();
        if (ids.Count == 0) return;

        var requests = db.Requests.Where(r => ids.Contains(r.StudentId));
        db.Payments.Where(p => requests.Any(r => r.Id == p.Award.RequestId)).ExecuteDelete();
        db.Awards.Where(a => requests.Any(r => r.Id == a.RequestId)).ExecuteDelete();
        db.Notices.Where(n => ids.Contains(n.StudentId)).ExecuteDelete();
        db.History.Where(h => requests.Any(r => r.Id == h.RequestId)).ExecuteDelete();
        db.Files.Where(f => requests.Any(r => r.Id == f.RequestId)).ExecuteDelete();
        db.Audit.Where(a => requests.Any(r => r.Id == a.RequestId)).ExecuteDelete();
        requests.ExecuteDelete();
        db.Grades.Where(g => ids.Contains(g.StudentId)).ExecuteDelete();
        db.Users.Where(u => ids.Contains(u.Id)).ExecuteDelete();
    }
}
