using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
public partial class Portal {
 IQueryable<Request> Visible(User u)=>db.Requests.Include(x=>x.Student).Include(x=>x.Service)
  .Where(x=>u.Role=="staff"?x.State!="Черновик":x.StudentId==u.Id);
 static object Summary(Request r)=>new{r.Id,r.Created,r.State,r.Message,r.Reason,r.ServiceId,r.Check,r.Version,service=r.Service.Title,student=r.Student.Name};
 [HttpGet("applications")] public object List(int? number,string? state,int? service,DateOnly? date,int page=1){
  var data=Visible(Me("staff","student"));
  if(number.HasValue)data=data.Where(x=>x.Id==number);
  if(state!=null)data=data.Where(x=>x.State==state);
  if(service.HasValue)data=data.Where(x=>x.ServiceId==service);
  if(date.HasValue){var from=date.Value.ToDateTime(TimeOnly.MinValue,DateTimeKind.Utc);var end=from.AddDays(1);data=data.Where(x=>x.Created>=from&&x.Created<end);}
  return data.OrderByDescending(x=>x.Id).Skip((Math.Clamp(page,1,100000)-1)*100).Take(100).AsEnumerable().Select(Summary).ToList();
 }
}
