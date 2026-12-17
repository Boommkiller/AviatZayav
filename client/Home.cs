using System.Windows;
using System.Windows.Controls;
namespace Permaviat;
public partial class MainWindow{
 async Task Home(){
  var d=await api.Send<Dashboard>("dashboard");vm.Unread=d.Unread;Shell("Главная");
  var pay=d.Payments.FirstOrDefault();
  var money=Stack(Split(H("Мои выплаты"),Link("Все выплаты →",Payments)));
  if(pay!=null){
   money.Children.Add(Split(Txt($"{pay.Amount:N2} ₽",32,Ink,true),Label(pay.State)));
   money.Children.Add(Txt(pay.Service+"    •    "+pay.Period.ToString("MM.yyyy"),15,Muted));
  }else{money.Children.Add(Txt("Пока нет начислений",24,Ink,true));money.Children.Add(Txt("После назначения здесь появятся сумма и период.",15,Muted));}
  money.Children.Add(Label("История обновляется после подтверждения выплаты"));
  var recent=Stack(Split(H("Мои заявления"),Link("Все →",Cases)));
  foreach(var x in d.Applications.Take(2))recent.Children.Add(CaseButton(x));
  if(!d.Applications.Any())recent.Children.Add(Txt("Выберите услугу, чтобы подать первое заявление.",16,Muted));
  var panels=Stack(Pair(Card(money),Card(recent)),Card(Tiles()));
  panels.Margin=new(14,12,14,0);
  Page(Banner(),panels,Txt("      Учебный стенд     /     Реестр — "+d.Registry,12,Muted));
 }
 Button CaseButton(Case x){
  var b=Btn(Split(Stack(Txt(x.Service,15,Ink,true),Txt($"№ {x.Id}    {x.Created.ToLocalTime():dd.MM.yyyy}",13,Muted)),Label(x.State)),()=>Details(x.Id),"#F6F9FF",Ink);
  b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new(12,8,12,8);return b;
 }
}
