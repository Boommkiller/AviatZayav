using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
public record Draft(int ServiceId,string Reason,int Version=0);
public partial class Portal {
 static void CheckVersion(Request r,int version){
  if(r.Version!=version)throw new Fault(409,"Заявление изменилось. Обновите список.");
 }
 Request Own(int id,int version){
  var me=Me("student");
  var r=db.Requests.SingleOrDefault(x=>x.Id==id&&x.StudentId==me.Id)??throw new Fault(404,"Заявление не найдено.");
  CheckVersion(r,version);
  if(r.State is not ("Черновик" or "На доработке"))throw new Fault(409,"Редактирование недоступно.");
  return r;
 }
 static string Clean(string text){
  if(string.IsNullOrWhiteSpace(text)||text.Length>1500)throw new Fault(400,"Введите от 1 до 1500 символов.");
  return text.Trim();
 }
 [HttpPost("applications")] public object Create(Draft input){
  var u=Me("student");
  if(db.Services.Find(input.ServiceId)==null)throw new Fault(400,"Выберите услугу.");
  var r=new Request{StudentId=u.Id,ServiceId=input.ServiceId,Reason=Clean(input.Reason)};
  db.Add(r);db.SaveChanges();return new{r.Id,r.Version};
 }
 [HttpPatch("applications/{id:int}")] public object Edit(int id,Draft input){
  var r=Own(id,input.Version);
  if(input.ServiceId!=r.ServiceId)throw new Fault(400,"Изменение вида услуги недоступно.");
  r.Reason=Clean(input.Reason);r.Version++;db.SaveChanges();return new{r.Id,r.Version};
 }
}
