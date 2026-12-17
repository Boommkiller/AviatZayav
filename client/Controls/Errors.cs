using System.Windows;
using System.Net;
using System.Net.Http;
namespace Permaviat;
public partial class MainWindow{
 bool busy;
 async Task Guard(Func<Task> action){
  if(busy)return;
  busy=true;vm.Message="";Loading.Visibility=Visibility.Visible;Body.IsEnabled=Menu.IsEnabled=Account.IsEnabled=Bottom.IsEnabled=false;
  try{await action();}
  catch(Exception e){
   if(e is HttpRequestException{StatusCode:HttpStatusCode.Unauthorized}&&vm.Role!=""){api.Authorize(null);vm.Role="";LoginPage();}
   vm.Message=e switch{
    HttpRequestException{StatusCode:null} or TaskCanceledException=>"Нет связи с сервером. Проверьте подключение и повторите действие.",
    HttpRequestException or InvalidOperationException=>e.Message,
    _=>"Не удалось выполнить действие. Проверьте выбранные данные и повторите попытку."};
   Diagnostics.Save(e);
  }finally{busy=false;Loading.Visibility=Visibility.Collapsed;Body.IsEnabled=Menu.IsEnabled=Account.IsEnabled=Bottom.IsEnabled=true;}
 }
}
