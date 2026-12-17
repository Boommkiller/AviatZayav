using System.Windows;
using System.Windows.Controls;
namespace Permaviat;
public partial class MainWindow{
 void LoginPage(){
  Header.Visibility=Rail.Visibility=Visibility.Collapsed;
  var login=new TextBox{Text="student"};var password=new PasswordBox{Padding=new(10),Margin=new(0,4,0,15)};
  var submit=Btn("Войти   →",async()=>{
   var session=await api.Send<Session>("auth/login",new{login=login.Text.Trim(),password=password.Password});
   password.Clear();api.Authorize(session.Token);vm.Role=session.User.Role;vm.Name=session.User.Name;vm.Unread=0;
   await Landing();
  });submit.IsDefault=true;
  var logo=new Image{Width=64,Height=62,Margin=new(0,0,15,0),Source=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/College.png"))};
  var panel=Card(Stack(Row(logo,Txt("Permaviat",34,Ink,true)),Txt("Стипендии и материальная помощь",18,Muted),Txt("Логин"),login,Txt("Пароль"),password,submit,
   Txt("Учебный стенд   /   student, staff, finance",14,Muted)),34);panel.Width=475;panel.Margin=new(0,80,0,40);Page(panel);
 }
 async Task Logout(){
  try{await api.Send<object>("auth/logout",new{});}finally{api.Authorize(null);vm.Role="";vm.Name="";LoginPage();}
 }
}
