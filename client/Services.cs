using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
namespace Permaviat;
public partial class MainWindow{
 readonly string[] Titles={"","Академическая стипендия","Социальная стипендия","Материальная помощь"};
 StackPanel Tiles(){
  var panel=new UniformGrid{Columns=3};
  for(int n=1;n<=3;n++){
   int id=n;var icon=Txt(new[]{"","\uE7BE","\uE716","\uEB51"}[id],30,Blue);icon.FontFamily=new("Segoe MDL2 Assets");
   var text=Stack(icon,Txt(Titles[id],17,Ink,true),Txt(new[]{"","По результатам учёбы","Для льготных категорий","В сложной ситуации"}[id],14,Muted));
   var button=Btn(Split(text,Txt("→",22,Blue)),()=>Form(id),"#F2F6FF",Ink);
   button.Padding=new(18,14,18,14);button.HorizontalContentAlignment=HorizontalAlignment.Stretch;panel.Children.Add(button);
  }
  return Stack(H("Доступные услуги"),panel);
 }
 async Task Services(int type){
  var list=await api.Send<List<Service>>("services");Shell("Стипендии");Page(Card(H("Выберите услугу")));
  foreach(var s in list.Where(x=>type<0||x.Id!=3))Body.Children.Add(Card(Split(Stack(H(s.Title),Txt(s.Requirement)),Btn("Подать заявление →",()=>Form(s.Id)))));
 }
}
