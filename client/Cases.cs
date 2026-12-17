using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.IO;
namespace Permaviat;
public partial class MainWindow{
 Task Cases()=>Queue(1);
 async Task Queue(int page){
  var rows=await api.Send<List<Case>>($"applications?page={page}");
  string title=vm.Role=="staff"?"Заявления":"Мои заявления";
  Shell(title);
  var tools=Row(Link("Обновить",()=>Queue(page)));
  if(page>1)tools.Children.Add(Link("←",()=>Queue(page-1)));
  if(rows.Count==100)tools.Children.Add(Link("→",()=>Queue(page+1)));
  if(vm.Role=="student")tools.Children.Add(Btn("Новое заявление",()=>Services(-1)));
  Page(Card(Stack(Split(H(title),tools),Table(rows,"Открыть",r=>Details(r.Id),("Id","№"),("Service","Услуга"),("Student","Студент"),("State","Статус"),("Check","Проверка"),("Created","Дата")))));
 }
 async Task Details(int id){
  var d=await api.Send<Details>($"applications/{id}");var a=d.Item;
  Shell(vm.Role=="staff"?"Заявления":"Мои заявления");
  var p=Stack(Split(H($"№ {a.Id}    {a.Service}"),Label(a.State)),Txt(a.Student),Txt(a.Reason,16,Muted));
  if(a.Check!="")p.Children.Add(Txt(a.Check,18,Blue,true));
  if(a.Message!="")p.Children.Add(Txt(a.Message));
  if(a.ServiceId==1)foreach(var g in d.Grades)p.Children.Add(Txt(g.Subject+"    "+g.Mark));
  foreach(var file in d.Files)p.Children.Add(Link("Открыть вложение    /    версия "+file.Version,async()=>{
   var bytes=await api.Send<byte[]>($"documents/{file.Id}");
   using var buffer=new MemoryStream(bytes);
   var pic=new BitmapImage();pic.BeginInit();pic.CacheOption=BitmapCacheOption.OnLoad;pic.DecodePixelWidth=1400;pic.StreamSource=buffer;pic.EndInit();
   new Window{Owner=this,Title="Вложение",Width=820,Height=640,Content=new Image{Source=pic}}.ShowDialog();
  }));
  if(vm.Role=="student"&&a.State is "Черновик" or "На доработке")p.Children.Add(Btn("Изменить и отправить",()=>Form(a.ServiceId,a)));
  if(vm.Role=="staff"&&a.State=="На рассмотрении")p.Children.Add(DecisionBox(a));
  p.Children.Add(H("История"));
  foreach(var n in d.History)p.Children.Add(Txt($"{n.Created.ToLocalTime():dd.MM HH:mm}    {n.State}    {n.Message}",14,Muted));
  p.Children.Add(Link("К списку заявлений",Cases));Page(Card(p));
 }
}
