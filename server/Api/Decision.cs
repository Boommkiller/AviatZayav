using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
public record Decision(int Version,string State,string Comment,decimal Amount,DateOnly Start,DateOnly End);
public partial class Portal{
 [HttpPost("applications/{id:int}/decision")] public async Task<object> Decide(int id,Decision form){
  var u=Me("staff");
  var r=Visible(u).SingleOrDefault(x=>x.Id==id)??throw new Fault(404,"Нет обращения.");
  CheckVersion(r,form.Version);
  if(r.State!="На рассмотрении"||form.State is not ("Одобрено" or "Отклонено" or "На доработке"))throw new Fault(409,"Переход недоступен.");
  var comment=Clean(form.Comment);
  if(form.State=="Одобрено"){
   if(form.Amount is <=0 or >9999999||decimal.Round(form.Amount,2)!=form.Amount||form.Start==default||form.End<form.Start)
    throw new Fault(400,"Проверьте сумму и период.");
   await ConfirmStudent(r.Student);
   db.Add(new Award{RequestId=r.Id,Amount=form.Amount,Start=form.Start,End=r.ServiceId==3?form.Start:form.End});
  }
  Record(r,u,form.State,comment);await db.SaveChangesAsync();return new{r.State,r.Version};
 }
}
