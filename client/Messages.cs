namespace Permaviat;
public partial class MainWindow {
 async Task Messages(){
  var list=await api.Send<List<Notice>>("notifications");
  vm.Unread=list.Count(x=>!x.Read);Shell("Уведомления");Page(Card(H("Уведомления")));
  if(list.Count==0)Body.Children.Add(Card(Txt("Новых сообщений нет.")));
  foreach(var n in list)Body.Children.Add(Card(Split(Stack(Txt($"Заявление № {n.RequestId}     {n.Created.ToLocalTime():dd.MM.yyyy HH:mm}",14,Muted),Txt(n.Text)),Link(n.Read?"Открыть":"Прочитать →",async()=>{
   await api.Send<object>($"notifications/{n.Id}/read",new{},true);
   if(!n.Read)vm.Unread=Math.Max(0,vm.Unread-1);await Details(n.RequestId);
  }))));
 }
}
