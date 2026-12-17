using Microsoft.AspNetCore.Mvc;
public partial class Portal {
 [HttpGet("me")] public object Profile(){var u=Me();return new{user=u,group=db.Set<StudyGroup>().Find(u.GroupId)?.Code,grades=db.Grades.Where(g=>g.StudentId==u.Id).Select(x=>new{x.Lesson.Subject,x.Mark,x.Lesson.Semester}).ToList()};}
 [HttpGet("services")] public object Services(){Me();return db.Services.OrderBy(x=>x.Id).ToList();}
 [HttpGet("services/{id:int}/requirements")] public object Requirements(int id){Me();return db.Services.Find(id)??throw new Fault(404,"Услуга не найдена.");}
}
