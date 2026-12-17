public partial class Portal{
 async Task ConfirmStudent(User u){
  if(string.IsNullOrWhiteSpace(u.ApplicantId))throw new Fault(409,"Нужна привязка профиля к записи абитуриента.");
  var checkedAt=DateTime.UtcNow;
  var result=await registry.Lookup(u.ApplicantId);
  var flag=result.Flag;
  var current=db.Users.Where(x=>x.Id==u.Id&&x.ApplicantId==u.ApplicantId&&(x.CheckedAt==null||x.CheckedAt<checkedAt));
  var changed=flag.HasValue?
   await Microsoft.EntityFrameworkCore.RelationalQueryableExtensions.ExecuteUpdateAsync(current,
    s=>s.SetProperty(x=>x.LastAttempt,result.Message).SetProperty(x=>x.CheckedAt,checkedAt).SetProperty(x=>x.IsStudent,flag)):
   await Microsoft.EntityFrameworkCore.RelationalQueryableExtensions.ExecuteUpdateAsync(current,
    s=>s.SetProperty(x=>x.LastAttempt,result.Message).SetProperty(x=>x.CheckedAt,checkedAt));
  if(changed==0)throw new Fault(409,"Есть более свежая проверка профиля. Обновите заявку.");
  if(flag!=true)throw new Fault(flag==false?403:503,result.Message);
 }
}
