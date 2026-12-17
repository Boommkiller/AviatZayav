using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace Permaviat;
public partial class MainWindow {
 async Task Form(int id,Case? existing=null){
  var service=await api.Send<Service>($"services/{id}/requirements");
  Shell(id==3?"Материальная помощь":"Стипендии");
  var reason=new TextBox{Text=existing?.Reason??"",Height=105,TextWrapping=TextWrapping.Wrap,MaxLength=1500,AcceptsReturn=true};
  var hint=Txt(existing==null?"Файл не выбран":"Без замены сохраняется последнее вложение.",14,Muted);
  string? file=null;
  var choose=Link("Выбрать файл",()=>{
   var dlg=new OpenFileDialog{Filter="Изображение|*.png;*.jpg;*.jpeg"};
   if(dlg.ShowDialog()==true){file=dlg.FileName;hint.Text=dlg.SafeFileName;}
   return Task.CompletedTask;
  });
  var pane=Stack(H(service.Title),Txt(service.Requirement),Txt("Основание или комментарий",15,Muted),reason);
  if(id!=1)pane.Children.Add(Stack(Row(choose,hint),Txt("JPG или PNG до 5 МБ. Используйте вымышленные документы.",13,Muted)));
  Change? draft=existing==null?null:new(existing.Id,existing.Version,null);
  async Task Save(bool submit){
   if(string.IsNullOrWhiteSpace(reason.Text))throw new InvalidOperationException("Укажите основание.");
   draft=await SaveDraft(id,reason.Text,draft);
   if(file!=null){draft=await api.Upload(draft,file);file=null;hint.Text="Документ загружен";}
   if(submit)await api.Send<Change>($"applications/{draft.Id}/submit",new{draft.Version});
   await Details(draft.Id);
  }
  pane.Children.Add(Row(Btn("Отправить заявление",()=>Save(true)),Link("Сохранить черновик",()=>Save(false)),Link("К заявлениям",Cases)));
  Page(Card(pane,30));
 }
}
