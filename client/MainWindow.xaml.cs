using System.Windows;
using System.Windows.Controls;
namespace Permaviat;
public partial class MainWindow:Window {
 readonly ApiClient api=new();
 readonly ViewModel vm=new();
 public MainWindow(){
  InitializeComponent();DataContext=vm;LoginPage();
  Width=Math.Min(Width,SystemParameters.WorkArea.Width-18);Height=Math.Min(Height,SystemParameters.WorkArea.Height-20);
 }
 void Shell(string current){
  Rail.Visibility=Header.Visibility=Visibility.Visible;Menu.Children.Clear();Account.Children.Clear();Bottom.Children.Clear();
  void Add(string glyph,string name,Func<Task> f){
   var icon=Txt(glyph,19,"White");icon.FontFamily=new("Segoe MDL2 Assets");icon.Width=34;
   var title=Txt(name,14,"White",name==current);title.Width=125;
   var btn=Btn(Row(icon,title),f,name==current?"#264C89":"#10254E");
   btn.Padding=new(10,9,2,9);btn.Margin=new(0,3,0,3);btn.HorizontalContentAlignment=HorizontalAlignment.Left;
   Menu.Children.Add(btn);
  }
  if(vm.Role=="student"){
   Add("\uE80F","Главная",Home);Add("\uE7BE","Стипендии",()=>Services(0));Add("\uEB51","Материальная помощь",()=>Form(3));
   Add("\uE8A5","Мои заявления",Cases);Add("\uE81C","История выплат",Payments);Add("\uEA8F","Уведомления",Messages);
   Account.Children.Add(Link($"Уведомления   {vm.Unread}",Messages));
  }else if(vm.Role=="staff")Add("\uE8A5","Заявления",Cases);
  else{Add("\uE8EF","Назначения",Awards);Add("\uE81C","Реестр выплат",Payments);}
  Add("\uE77B","Профиль",ProfilePage);
  Account.Children.Add(Btn(vm.Name.Split(' ')[0]+"   ⌄",ProfilePage,"White",Ink));
  Bottom.Children.Add(Btn("Выйти    →",Logout,"#1A3665"));
 }
 Task Landing()=>vm.Role=="student"?Home():vm.Role=="staff"?Cases():Awards();
}
