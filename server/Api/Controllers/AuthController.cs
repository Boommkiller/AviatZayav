using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AviatZayav.Api.Controllers;

/// <summary>Вход, выход, профиль и справочник услуг.</summary>
[Route("api/v1")]
public class AuthController : PortalController
{
    /// <summary>
    /// Студент входит по email и паролю электронной приёмной (данные берутся из API студентов).
    /// Сотрудник и бухгалтер входят по локальному логину.
    /// </summary>
    [HttpPost("auth/login"), EnableRateLimiting("login")]
    public async Task<object> Login(LoginForm input)
    {
        var login = input.Login?.Trim() ?? "";
        if (login.Contains('@')) return await StudentLogin(login, input.Password ?? "");

        var user = Db.Users.SingleOrDefault(x => x.Login == login && x.Role != "student");
        if (user == null || user.Hash == "" ||
            new PasswordHasher<User>().VerifyHashedPassword(user, user.Hash, input.Password ?? "") == PasswordVerificationResult.Failed)
            throw new Fault(401, "Проверьте логин и пароль.");
        return new { token = Sessions.Issue(user.Id), user };
    }

    async Task<object> StudentLogin(string email, string password)
    {
        var external = await Students.Login(email, password)
                       ?? throw new Fault(401, "Проверьте email и пароль электронной приёмной.");
        var info = external.User!;
        if (info.IsStudent != true) throw new Fault(403, "Вход доступен только зачисленным студентам техникума.");
        if (info.ApplicantId is not int applicantId) throw new Fault(409, "В электронной приёмной нет анкеты студента.");

        var key = applicantId.ToString();
        var user = Db.Users.SingleOrDefault(x => x.ApplicantId == key);
        if (user == null)
        {
            user = new User { Login = email, Name = email, Role = "student", ApplicantId = key };
            Db.Users.Add(user);
        }
        if (user.Role != "student") throw new Fault(409, "Запись уже привязана к сотруднику.");

        user.Login = info.Email ?? email;
        user.Name = string.IsNullOrWhiteSpace(info.DisplayName) ? user.Login : info.DisplayName.Trim();
        user.IsStudent = true;
        user.CheckedAt = DateTime.UtcNow;
        user.LastAttempt = "Статус подтверждён при входе";

        if (await Students.GroupName(applicantId) is string group)
            user.Group = Db.Set<StudyGroup>().SingleOrDefault(g => g.Code == group) ?? new StudyGroup { Code = group };

        await Db.SaveChangesAsync();
        return new { token = Sessions.Issue(user.Id, external.Token), user };
    }

    [HttpPost("auth/logout")]
    public object Logout()
    {
        Sessions.End(Token);
        return new { ok = true };
    }

    [HttpGet("me")]
    public object Profile()
    {
        var u = Me();
        return new
        {
            user = u,
            group = Db.Set<StudyGroup>().Find(u.GroupId)?.Code,
            grades = Db.Grades.Where(g => g.StudentId == u.Id)
                .Select(x => new { x.Lesson.Subject, x.Mark, x.Lesson.Semester }).ToList()
        };
    }

    [HttpGet("services")]
    public object Services()
    {
        Me();
        return Db.Services.OrderBy(x => x.Id).ToList();
    }

    [HttpGet("services/{id:int}/requirements")]
    public object Requirements(int id)
    {
        Me();
        return Db.Services.Find(id) ?? throw new Fault(404, "Услуга не найдена.");
    }
}
