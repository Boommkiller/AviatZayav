using System.Windows.Controls;
namespace Permaviat;
public partial class MainWindow{
 async Task Awards(){
  var rows=await api.Send<List<Award>>("awards");Shell("Назначения");
  var when=new DatePicker{SelectedDate=DateTime.Today,Width=160};
  Page(Card(Stack(Split(H("Назначения"),Link("Обновить",Awards)),Row(Txt("Дата в периоде назначения     "),when),
   Table(rows,"Начислить за выбранный период",async a=>{
    await api.Send<object>($"awards/{a.Id}/payments",new{period=DateOnly.FromDateTime(when.SelectedDate??DateTime.Today)});await Payments();
   },("RequestId","Заявка"),("Student","Студент"),("Service","Услуга"),("Amount","Сумма, ₽"),("Start","С"),("End","По")))));
 }
}
