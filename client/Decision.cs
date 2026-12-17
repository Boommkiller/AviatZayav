using System.Windows.Controls;
namespace Permaviat;
public partial class MainWindow{
 StackPanel DecisionBox(Case a){
  var reason=new TextBox();var sum=new TextBox{Width=150,Text="12500"};
  var start=new DatePicker{SelectedDate=DateTime.Today,Width=155};
  var end=new DatePicker{SelectedDate=DateTime.Today.AddMonths(5),Width=155,IsEnabled=a.ServiceId!=3};
  async Task Decide(string state){
   if(!decimal.TryParse(sum.Text,out var amount))amount=0;
   var from=DateOnly.FromDateTime(start.SelectedDate??DateTime.Today);
   var until=a.ServiceId==3?from:DateOnly.FromDateTime(end.SelectedDate??DateTime.Today);
   await api.Send<object>($"applications/{a.Id}/decision",new{state,a.Version,amount,start=from,end=until,comment=reason.Text});await Details(a.Id);
  }
  return Stack(H("Решение сотрудника"),Txt("Комментарий для студента"),reason,Row(Txt("Сумма, ₽   "),sum,Txt("     С   "),start,Txt("    По    "),end),
   Row(Btn("Одобрить",()=>Decide("Одобрено")),Link("На доработку",()=>Decide("На доработке")),Link("Отклонить",()=>Decide("Отклонено"))));
 }
}
