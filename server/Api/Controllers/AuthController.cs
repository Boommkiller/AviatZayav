using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AviatZayav.Api.Controllers;

/// <summary>Вход и выход, профиль текущего пользователя, справочник услуг (виды стипендий и помощи).</summary>
[Tags("Вход и профиль")]
[Route("api/v1")]
public class AuthController : PortalController
{
    /// <summary>Вход в систему.</summary>
    /// <remarks>Студент указывает в поле login свой email и пароль электронной приёмной — сервер проверяет их во внешнем API и пускает только зачисленных студентов (isStudent = true). Сотрудник входит логином staff, бухгалтер — finance. Токен из ответа вставьте в Authorize. Не более 30 попыток в минуту.</remarks>
    /// <param name="input">Логин (email студента или логин сотрудника) и пароль.</param>
    /// <response code="200">Вход выполнен: token — токен сессии на 2 часа, user — данные пользователя.</response>
    /// <response code="401">Неверный логин, email или пароль.</response>
    /// <response code="403">Учётная запись не является студентом техникума или заблокирована.</response>
    /// <response code="429">Слишком много попыток входа, повторите через минуту.</response>
    /// <response code="503">API электронной приёмной недоступен.</response>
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

    /// <summary>Выход: завершает текущую сессию.</summary>
    /// <response code="200">Сессия завершена.</response>
    [HttpPost("auth/logout")]
    public object Logout()
    {
        Sessions.End(Token);
        return new { ok = true };
    }

    /// <summary>Профиль текущего пользователя: данные, группа и итоговые оценки.</summary>
    /// <response code="200">Профиль.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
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

    /// <summary>Список услуг: академическая стипендия (1), социальная стипендия (2), материальная помощь (3).</summary>
    /// <response code="200">Услуги с требованиями к заявлению.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    [HttpGet("services")]
    public object Services()
    {
        Me();
        return Db.Services.OrderBy(x => x.Id).ToList();
    }

    /// <summary>Требования к заявлению по выбранной услуге.</summary>
    /// <param name="id">Номер услуги: 1, 2 или 3.</param>
    /// <response code="200">Услуга и текст требований.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="404">Услуга не найдена.</response>
    [HttpGet("services/{id:int}/requirements")]
    public object Requirements(int id)
    {
        Me();
        return Db.Services.Find(id) ?? throw new Fault(404, "Услуга не найдена.");
    }
}
