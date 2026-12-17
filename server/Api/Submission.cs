using Microsoft.AspNetCore.Mvc;
public record VersionForm(int Version);
public partial class Portal {
 [HttpPost("applications/{id:int}/submit")]
 public async Task<object> Submit(int id,VersionForm form){
  var r=Own(id,form.Version);var u=Me("student");
  await ConfirmStudent(u);
  RouteResult route;
  if(r.ServiceId==1){
   var lessons=db.Lessons.Where(x=>x.GroupId==u.GroupId&&x.Semester==1);
   bool good=lessons.Any()&&lessons.All(l=>db.Grades.Any(g=>g.StudentId==u.Id&&g.LessonId==l.Id&&g.Mark>=4));
   route=good?new("Ведомость сверена","Оценки подтверждены. Ожидается решение сотрудника."):new("Ручная проверка","Сотрудник сверит оценки по ведомости.");
  }else{
   var doc=db.Files.Where(x=>x.RequestId==id).OrderByDescending(x=>x.Version).FirstOrDefault();
   route=doc==null?new("Нет файла","Приложите документ по требованиям услуги.",true):
    Rules.Document(r.ServiceId,u.Name,await analysis.Read(FilePath(doc.StorageKey),doc.Mime));
  }
  r.Check=route.Mode;
  Record(r,u,route.Fix?"На доработке":"На рассмотрении",route.Text);
  await db.SaveChangesAsync();return new{r.Id,r.Version,r.State,r.Message,r.Check};
 }
}
