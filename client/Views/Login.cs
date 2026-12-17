using System.Windows;
using System.Windows.Controls;
namespace Permaviat;
public partial class MainWindow{
 void LoginPage(){
  Header.Visibility=Rail.Visibility=Visibility.Collapsed;
  var login=new TextBox{ToolTip="Студент — email электронной приёмной, сотрудник — логин"};var password=new PasswordBox{Padding=new(10),Margin=new(0,4,0,15)};
  var submit=Btn("Войти   →",async()=>{
   var session=await api.Auth.Login(login.Text.Trim(),password.Password);
   password.Clear();vm.Role=session.User.Role;vm.Name=session.User.Name;vm.Unread=0;
   await Landing();
  });submit.IsDefault=true;
  var logo=new Image{Width=64,Height=62,Margin=new(0,0,15,0),Source=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/College.png"))};
  var panel=Card(Stack(Row(logo,Txt("Permaviat",34,Ink,true)),Txt("Стипендии и материальная помощь",18,Muted),Txt("Email студента или логин сотрудника"),login,Txt("Пароль"),password,submit,
   Txt("Студенты входят по email и паролю электронной приёмной техникума.",14,Muted)),34);panel.Width=475;panel.Margin=new(0,80,0,40);Page(panel);
 }
 async Task Logout(){
  try{await api.Auth.Logout();}finally{vm.Role="";vm.Name="";LoginPage();}
 }
}
