using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
public partial class Portal{
 [HttpGet("payments")] public object Payments(){
  var u=Me("student","finance");
  return db.Payments.Where(p=>u.Role=="finance"||p.Award.Request.StudentId==u.Id).OrderByDescending(p=>p.Id)
   .Select(p=>new{p.Id,p.AwardId,p.Award.Amount,p.Period,p.PaidAt,student=p.Award.Request.Student.Name,service=p.Award.Request.Service.Title,state=p.Paid?"Выплачено":"Начислено"}).ToList();
 }
 [HttpPost("payments/{id:int}/confirm")] public object Pay(int id){
  var u=Me("finance");var p=db.Payments.Include(x=>x.Award).ThenInclude(x=>x.Request).SingleOrDefault(x=>x.Id==id)??throw new Fault(404,"Нет платежа.");
  if(p.Paid)throw new Fault(409,"Уже выплачено.");
  p.Paid=true;p.PaidAt=DateTime.UtcNow;
  Notify(p.Award.Request,$"Выплачено {p.Award.Amount:N2} ₽.");LogAction(p.Award.RequestId,u.Id,"Выплачено");db.SaveChanges();return new{p.Paid};
 }
}
