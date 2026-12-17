using Microsoft.AspNetCore.Mvc;

namespace AviatZayav.Api.Controllers;

/// <summary>Уведомления студента и сводка для главной страницы.</summary>
[Route("api/v1")]
public class NotificationsController : PortalController
{
    [HttpGet("notifications")]
    public object Notices()
    {
        var u = Me("student");
        return Db.Notices.Where(x => x.StudentId == u.Id).OrderByDescending(x => x.Id).ToList();
    }

    [HttpPatch("notifications/{id:int}/read")]
    public object Read(int id)
    {
        var u = Me("student");
        var n = Db.Notices.SingleOrDefault(x => x.StudentId == u.Id && x.Id == id) ?? throw new Fault(404, "Сообщение не найдено.");
        n.Read = true;
        Db.SaveChanges();
        return new { n.Read };
    }

    [HttpGet("dashboard")]
    public object Dashboard()
    {
        var u = Me("student");
        return new
        {
            applications = ApplicationList(null, null, null, null, 1),
            payments = PaymentList(u),
            unread = Db.Notices.Count(x => x.StudentId == u.Id && !x.Read),
            registry = "API студентов"
        };
    }
}
