using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
namespace Permaviat;
public partial class MainWindow{
 StackPanel Table<T>(List<T> rows,string action,Func<T,Task> click,params (string,string)[] columns) where T:class{
  var query=new TextBox{ToolTip="Поиск по номеру, виду, дате или статусу"};
  var grid=new DataGrid{AutoGenerateColumns=false,IsReadOnly=true,SelectionMode=DataGridSelectionMode.Single,
   HeadersVisibility=DataGridHeadersVisibility.Column,GridLinesVisibility=DataGridGridLinesVisibility.Horizontal,
   RowHeight=45,ColumnHeaderHeight=41,Background=ColorOf("White"),BorderBrush=ColorOf(Pale),HorizontalGridLinesBrush=ColorOf(Pale),
   AlternatingRowBackground=ColorOf("#F6F9FF"),MaxHeight=460,MinHeight=95,ItemsSource=rows,Margin=new(0,4,0,15)};
  foreach(var(key,title) in columns)grid.Columns.Add(new DataGridTextColumn{Header=title,Binding=new Binding(key){StringFormat=key=="Created"?"dd.MM.yyyy":key=="Amount"?"N2":null},Width=new DataGridLength(key=="Id"?.42:key=="Service"?1.8:1,DataGridLengthUnitType.Star),MinWidth=key=="Id"?46:104});
  var services=new ComboBox{Width=235,Margin=new(0,0,10,4),Padding=new(6),ItemsSource=Titles.Select(x=>x==""?"Все услуги":x).ToArray(),SelectedIndex=0};
  var states=new ComboBox{Width=172,Margin=new(0,0,10,4),Padding=new(6),ItemsSource=typeof(T)==typeof(Case)?new[]{"Все статусы","Черновик","На рассмотрении","На доработке","Одобрено","Отклонено"}:new[]{"Все статусы","Начислено","Выплачено"},SelectedIndex=0};
  var month=new ComboBox{Width=160,Padding=new(6),Margin=new(0,0,10,4),ItemsSource=rows.OfType<Payment>().Select(x=>x.Period.ToString("MM.yyyy")).Distinct().Prepend("Все периоды").ToArray(),SelectedIndex=0};
  void Filter(){
   CollectionViewSource.GetDefaultView(rows).Filter=r=>{
    var (service,state)=r switch{Case c=>(c.Service,c.State),Payment p=>(p.Service,p.State),Award a=>(a.Service,""),_=>("","")};
    return (services.SelectedIndex<=0||service==services.SelectedItem as string)
     &&(states.SelectedIndex<=0||state==states.SelectedItem as string)
     &&(month.SelectedIndex<=0||r is Payment payment&&payment.Period.ToString("MM.yyyy")==month.SelectedItem as string)
     && r.ToString()!.Contains(query.Text.Trim(),StringComparison.CurrentCultureIgnoreCase);
   };
  }
  query.TextChanged+=(_,_)=>Filter();
  services.SelectionChanged+=(_,_)=>Filter();states.SelectionChanged+=(_,_)=>Filter();month.SelectionChanged+=(_,_)=>Filter();
  var options=Row(services);
  if(typeof(T)!=typeof(Award))options.Children.Add(states);
  if(typeof(T)==typeof(Payment))options.Children.Add(month);
  Task Open()=>grid.SelectedItem is T item?click(item):throw new InvalidOperationException("Выберите строку в таблице.");
  grid.MouseDoubleClick+=async(_,_)=>{if(grid.SelectedItem!=null)await Guard(Open);};
  var p=Stack(Txt("Поиск по загруженной странице",14,Muted),query,options,grid);
  if(rows.Count==0)p.Children.Add(Txt("Записей пока нет.",16,Muted));else p.Children.Add(Row(Btn(action,Open)));
  return p;
 }
}
