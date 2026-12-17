using Microsoft.AspNetCore.Mvc;
public partial class Portal {
 void Record(Request r,User actor,string state,string message){
  r.State=state;r.Message=message;r.Version++;
  db.History.Add(new History{RequestId=r.Id,Version=r.Version,State=state,Message=message,Check=r.Check});
  Notify(r,state+". "+message);
  LogAction(r.Id,actor.Id,state);
 }
 void Notify(Request r,string text)=>db.Notices.Add(new Notice{RequestId=r.Id,StudentId=r.StudentId,Text=text});
 [HttpGet("applications/{id:int}")] public object Detail(int id){
  var u=Me("staff","student");
  var row=Visible(u).SingleOrDefault(x=>x.Id==id)??throw new Fault(404,"Заявление не найдено.");
  return new{item=Summary(row),history=db.History.Where(h=>h.RequestId==id).OrderBy(h=>h.Id).ToList(),
   files=db.Files.Where(x=>x.RequestId==id).OrderByDescending(x=>x.Version).ToList(),
   grades=db.Grades.Where(g=>g.StudentId==row.StudentId).Select(g=>new{g.Mark,g.Lesson.Subject,g.Lesson.Semester}).ToList()};
 }
}
