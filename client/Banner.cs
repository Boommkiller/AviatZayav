using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Permaviat;
public partial class MainWindow{
 static readonly BitmapImage SourceImage=new(new Uri("pack://application:,,,/Assets/Reference.png"));
 static ImageBrush Slice(Rect rect)=>new(SourceImage){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=rect,Stretch=Stretch.Fill};
 Grid Banner(){
  var hero=new Grid{Background=Slice(new Rect(246,129,1260,299))};
  var gradient=new LinearGradientBrush{StartPoint=new(0,0),EndPoint=new(1,0)};
  gradient.GradientStops.Add(new(System.Windows.Media.Color.FromRgb(224,235,255),0));gradient.GradientStops.Add(new(System.Windows.Media.Color.FromRgb(183,208,246),.49));gradient.GradientStops.Add(new(Colors.Transparent,.55));
  hero.Children.Add(new Border{Background=gradient});
  var title=Txt("Назначение и выплата\nакадемических и социальных\nстипендий, материальной помощи",34,Ink,true);
  var button=Btn("Подать заявление     →",()=>Services(-1));button.HorizontalAlignment=HorizontalAlignment.Left;
  var content=Stack(new Viewbox{Child=title,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left},Txt("Быстро. Удобно. Прозрачно.",17),button);
  content.Margin=new(34,24,0,24);
  hero.Children.Add(Pair(content,new Border(),1.03));return hero;
 }
}
