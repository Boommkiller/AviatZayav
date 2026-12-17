using Microsoft.AspNetCore.Identity;

namespace AviatZayav.Api.Infrastructure;

/// <summary>Начальное наполнение новой базы: учебные пользователи и справочник услуг.</summary>
static class Seed
{
    public static void Fill(Database db, string password)
    {
        if (db.Users.Any()) return;

        var group = new StudyGroup { Code = "ИСП-ДЕМО" };

        User Add(string login, string name, string role, string? code = null)
        {
            var u = new User { Login = login, Name = name, Role = role, ApplicantId = code, Group = code != null ? group : null };
            u.Hash = new PasswordHasher<User>().HashPassword(u, password);
            db.Add(u);
            return u;
        }

        var a = Add("student", "Иванов Иван Иванович", "student", "A-104");
        Add("other", "Петрова Анна Игоревна", "student", "A-105");
        Add("applicant", "Орлов Никита Олегович", "student", "A-106");
        var teacher = Add("staff", "Соколова Елена Андреевна", "staff");
        Add("finance", "Крылов Олег Петрович", "finance");

        foreach (var subject in new[] { "Базы данных", "Программирование" })
            db.Add(new Grade
            {
                Student = a,
                Lesson = new Lesson { Teacher = teacher, Group = group, Subject = subject, Semester = 1 },
                Mark = subject == "Базы данных" ? 4 : 5
            });

        db.Services.AddRange(
            new Service { Id = 1, Title = "Академическая стипендия", Requirement = "Итоговые оценки за семестр 1 берутся из ведомости." },
            new Service { Id = 2, Title = "Социальная стипендия", Requirement = "Приложите действующую справку о праве на социальную стипендию." },
            new Service { Id = 3, Title = "Материальная помощь", Requirement = "Опишите причину и приложите подтверждающий документ." });

        db.SaveChanges();
    }
}
