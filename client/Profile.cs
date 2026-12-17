namespace Permaviat;
public partial class MainWindow{
 async Task ProfilePage(){
  var p=await api.Send<Profile>("me");Shell("Профиль");
  var body=Stack(H(p.User.Name),Txt("Логин   "+p.User.Login),Txt("Группа   "+(p.Group??"—")));
  if(p.Grades.Count>0)body.Children.Add(H("Итоговые оценки"));
  foreach(var g in p.Grades)body.Children.Add(Txt(g.Subject+"   ·   "+g.Mark));
  Page(Card(body));
 }
}
