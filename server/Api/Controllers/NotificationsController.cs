using Microsoft.AspNetCore.Mvc;

namespace AviatZayav.Api.Controllers;

/// <summary>Уведомления студента о смене статусов и выплатах, сводка для главной страницы клиента.</summary>
[Tags("Уведомления и главная")]
[Route("api/v1")]
public class NotificationsController : PortalController
{
    /// <summary>Уведомления студента, новые сверху.</summary>
    /// <response code="200">Уведомления.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="403">Недостаточно прав (доступно: student).</response>
    [HttpGet("notifications")]
    public object Notices()
    {
        var u = Me("student");
        return Db.Notices.Where(x => x.StudentId == u.Id).OrderByDescending(x => x.Id).ToList();
    }

    /// <summary>Отметить уведомление прочитанным.</summary>
    /// <param name="id">Номер уведомления.</param>
    /// <response code="200">Отмечено.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="403">Недостаточно прав (доступно: student).</response>
    /// <response code="404">Уведомление не найдено.</response>
    [HttpPatch("notifications/{id:int}/read")]
    public object Read(int id)
    {
        var u = Me("student");
        var n = Db.Notices.SingleOrDefault(x => x.StudentId == u.Id && x.Id == id) ?? throw new Fault(404, "Сообщение не найдено.");
        n.Read = true;
        Db.SaveChanges();
        return new { n.Read };
    }

    /// <summary>Сводка для главной страницы студента: заявления, выплаты, число непрочитанных уведомлений.</summary>
    /// <response code="200">Сводка.</response>
    /// <response code="401">Нет сессии или она истекла — выполните вход заново.</response>
    /// <response code="403">Недостаточно прав (доступно: student).</response>
    [HttpGet("dashboard")]
    public object Dashboard()
    {
        var u = Me("student");
        return new
        {
            applications = ApplicationList(null, null, null, null, 1),
            payments = PaymentList(u),
            unread = Db.Notices.Count(x => x.StudentId == u.Id && !x.Read),
            registry = Students.Demo ? "Демо-приёмная" : "API студентов"
        };
    }
}
