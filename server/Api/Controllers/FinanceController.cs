using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AviatZayav.Api.Controllers;

/// <summary>Назначения, начисления и подтверждение учебных выплат.</summary>
[Route("api/v1")]
public class FinanceController : PortalController
{
    IQueryable<Award> AllAwards() =>
        Db.Awards.Include(x => x.Request).ThenInclude(x => x.Service)
                 .Include(x => x.Request).ThenInclude(x => x.Student);

    [HttpGet("awards")]
    public object Awards()
    {
        Me("finance");
        return AllAwards().OrderByDescending(x => x.Id)
            .Select(x => new { x.Id, x.RequestId, x.Amount, x.Start, x.End, student = x.Request.Student.Name, service = x.Request.Service.Title })
            .ToList();
    }

    [HttpPost("awards/{id:int}/payments")]
    public async Task<object> Accrue(int id, PeriodForm form)
    {
        var actor = Me("finance");
        var a = AllAwards().SingleOrDefault(x => x.Id == id) ?? throw new Fault(404, "Назначение отсутствует.");
        if (form.Period < a.Start || form.Period > a.End) throw new Fault(400, "Укажите дату в пределах назначения.");

        var period = a.Request.ServiceId == 3 ? a.Start : new DateOnly(form.Period.Year, form.Period.Month, 1);
        if (Db.Payments.Any(x => x.AwardId == id && x.Period == period)) throw new Fault(409, "Уже начислено.");

        await ConfirmStudent(a.Request.Student);
        var p = new Payment { AwardId = id, Period = period };
        Db.Add(p);
        LogAction(a.RequestId, actor.Id, "Начислено");
        Notify(a.Request, $"Начислено {a.Amount:N2} ₽.");
        await Db.SaveChangesAsync();
        return new { p.Id };
    }

    [HttpGet("payments")]
    public object Payments() => PaymentList(Me("student", "finance"));

    [HttpPost("payments/{id:int}/confirm")]
    public object Pay(int id)
    {
        var u = Me("finance");
        var p = Db.Payments.Include(x => x.Award).ThenInclude(x => x.Request).SingleOrDefault(x => x.Id == id)
                ?? throw new Fault(404, "Нет платежа.");
        if (p.Paid) throw new Fault(409, "Уже выплачено.");

        p.Paid = true;
        p.PaidAt = DateTime.UtcNow;
        Notify(p.Award.Request, $"Выплачено {p.Award.Amount:N2} ₽.");
        LogAction(p.Award.RequestId, u.Id, "Выплачено");
        Db.SaveChanges();
        return new { p.Paid };
    }
}
