using System.Windows;
namespace Permaviat;
public partial class MainWindow{
 async Task Payments(){
  var rows=await api.Send<List<Payment>>("payments");bool finance=vm.Role=="finance";
  string title=finance?"Реестр выплат":"История выплат";Shell(title);
  Page(Card(Stack(Split(H(title),Link("Обновить",Payments)),Table(rows,finance?"Подтвердить выплату":"Подробнее",async p=>{
   if(!finance){MessageBox.Show(this,$"{p.Service}\n{p.Amount:N2} ₽\n{p.State}   {p.PaidAt?.ToLocalTime():dd.MM.yyyy}","Учебная выплата");return;}
   if(MessageBox.Show(this,$"Подтвердить учебную выплату {p.Amount:N2} ₽?","Реестр",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
   await api.Send<object>($"payments/{p.Id}/confirm",new{});await Payments();
  },("Id","№"),("Student","Студент"),("Service","Услуга"),("Amount","Сумма, ₽"),("Period","Период"),("State","Статус")))));
 }
}
