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
        if (db.Users.Any(x => x.Role != "student")) return;

        void Add(string login, string name, string role)
        {
            var u = new User { Login = login, Name = name, Role = role };
            u.Hash = new PasswordHasher<User>().HashPassword(u, password);
            db.Add(u);
        }

        Add("staff", "Соколова Елена Андреевна", "staff");
        Add("finance", "Крылов Олег Петрович", "finance");

        if (!db.Services.Any())
            db.Services.AddRange(
                new Service { Id = 1, Title = "Академическая стипендия", Requirement = "Сотрудник сверит итоговые оценки за семестр по ведомости." },
                new Service { Id = 2, Title = "Социальная стипендия", Requirement = "Приложите действующую справку о праве на социальную стипендию." },
                new Service { Id = 3, Title = "Материальная помощь", Requirement = "Опишите причину и приложите подтверждающий документ." });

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
