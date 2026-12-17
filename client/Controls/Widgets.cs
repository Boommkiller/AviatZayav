using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
namespace Permaviat;
public partial class MainWindow {
 const string Ink="#10244B",Muted="#50678B",Blue="#2052AB",Pale="#EDF4FF";
 static Brush ColorOf(string c)=>(Brush)new BrushConverter().ConvertFromString(c)!;
 static TextBlock Txt(string s,double size=16,string color=Ink,bool bold=false)=>new(){Text=s,FontSize=size,Foreground=ColorOf(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new(0,4,0,5),VerticalAlignment=VerticalAlignment.Center};
 static StackPanel Stack(params UIElement[] children){var p=new StackPanel();foreach(var c in children)p.Children.Add(c);return p;}
 static WrapPanel Row(params UIElement[] children){var p=new WrapPanel{VerticalAlignment=VerticalAlignment.Center};foreach(var c in children)p.Children.Add(c);return p;}
 static Border Card(UIElement content,double pad=21)=>new(){Background=Brushes.White,CornerRadius=new(15),Margin=new(8),Padding=new(pad),Child=content,Effect=new DropShadowEffect{BlurRadius=15,ShadowDepth=3,Opacity=.09}};
 static Border Label(string s)=>new(){Child=Txt(s,13,Blue,true),CornerRadius=new(16),Padding=new(12,1,12,1),Background=ColorOf(Pale),VerticalAlignment=VerticalAlignment.Center};
 Button Btn(object text,Func<Task> action,string bg=Ink,string fg="White"){
  var b=new Button{Content=text,Background=ColorOf(bg),Foreground=ColorOf(fg),VerticalContentAlignment=VerticalAlignment.Center};
  b.Click+=async(_,_)=>await Guard(action);return b;
 }
 Button Link(string s,Func<Task> f)=>Btn(s,f,Pale,Blue);
 static DockPanel Split(UIElement left,UIElement right){
  var p=new DockPanel();DockPanel.SetDock(right,Dock.Right);p.Children.Add(right);p.Children.Add(left);return p;
 }
 static Grid Pair(UIElement a,UIElement b,double weight=1.28){
  var g=new Grid();g.ColumnDefinitions.Add(new(){Width=new(weight,GridUnitType.Star)});g.ColumnDefinitions.Add(new(){Width=new(1,GridUnitType.Star)});
  Grid.SetColumn(b,1);g.Children.Add(a);g.Children.Add(b);return g;
 }
 void Page(params UIElement[] content){Body.Children.Clear();foreach(var c in content)Body.Children.Add(c);Scroll.ScrollToTop();}
 static TextBlock H(string s)=>Txt(s,22,Ink,true);
}
