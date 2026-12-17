using Microsoft.AspNetCore.Mvc;
public partial class Portal{
 [HttpGet("notifications")] public object Notices(){
  var u=Me("student");return db.Notices.Where(x=>x.StudentId==u.Id).OrderByDescending(x=>x.Id).ToList();
 }
 [HttpPatch("notifications/{id:int}/read")] public object Read(int id){
  var u=Me("student");
  var n=db.Notices.SingleOrDefault(x=>x.StudentId==u.Id&&x.Id==id)??throw new Fault(404,"Сообщение не найдено.");
  n.Read=true;db.SaveChanges();return new{n.Read};
 }
 [HttpGet("dashboard")] public object Dashboard(){
  var u=Me("student");
  return new{applications=List(null,null,null,null),payments=Payments(),unread=db.Notices.Count(x=>x.StudentId==u.Id&&!x.Read),registry=registry.Mode};
 }
}
