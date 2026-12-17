using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AviatZayav.Api.Controllers;

/// <summary>Вход, выход, профиль и справочник услуг.</summary>
[Route("api/v1")]
public class AuthController : PortalController
{
    [HttpPost("auth/login"), EnableRateLimiting("login")]
    public object Login(LoginForm input)
    {
        var user = Db.Users.SingleOrDefault(x => x.Login == input.Login);
        if (user == null || new PasswordHasher<User>().VerifyHashedPassword(user, user.Hash, input.Password) == PasswordVerificationResult.Failed)
            throw new Fault(401, "Проверьте логин и пароль.");
        return new { token = Sessions.Issue(user.Id), user };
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
