using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
namespace Permaviat;
public partial class MainWindow{
 internal async Task Verify(string path){
  if(Environment.GetEnvironmentVariable("AVIAT_SERVER")!="http://127.0.0.1:51888")throw new InvalidOperationException("Use test server on loopback");
  void Snapshot(string name,int w=1366,int h=768){
   var root=(FrameworkElement)Content;
   root.Measure(new Size(w,h));root.Arrange(new Rect(0,0,w,h));root.UpdateLayout();
   var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
   var visual=new DrawingVisual();
   using(var context=visual.RenderOpen()){context.DrawRectangle(Background,null,new Rect(0,0,w,h));context.DrawRectangle(new VisualBrush(root){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,w,h)},null,new Rect(0,0,w,h));}
   bmp.Render(visual);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
   using var stream=File.Create(Path.Combine(path,name+".png"));encoder.Save(stream);
  }
  Snapshot("login");
  int id=0;
  foreach(var login in new[]{"student","staff","finance","student"}){
   var s=await api.Send<Session>("auth/login",new{login,password="Demo-2026!"});api.Authorize(s.Token);vm.Role=s.User.Role;vm.Name=s.User.Name;
   await Landing();Snapshot(id!=0&&login=="student"?"result":login);
   if(login=="student"){
    if(id==0){
     var a=await SaveDraft(3,"Учебный пример. Замена учебников после затопления.",null);
     id=a.Id;
     a=await api.Upload(a,Path.Combine(path,"login.png"));
     await api.Send<Change>($"applications/{id}/submit",new{a.Version});
     await Details(id);Snapshot("manual");
    }else{
     var board=await api.Send<Dashboard>("dashboard");
     if(board.Payments.Count==0||board.Unread==0)throw new InvalidOperationException("Dashboard mismatch");
     Snapshot("wide",1510,960);
    }
    await Form(2);Snapshot("form");
    await Messages();await Services(-1);await Cases();await Payments();
   }
   if(login=="staff"){
    var row=(await api.Send<Details>($"applications/{id}")).Item;
    if(row.Check!="Ручная проверка")throw new InvalidOperationException("Manual fallback missing");
    await Details(id);Snapshot("decision");
    await api.Send<object>($"applications/{id}/decision",new{row.Version,state="Одобрено",comment="Учебный пример",amount=12500,start="2026-12-15",end="2026-12-15"});
   }
   if(login=="finance"){
    var a=(await api.Send<List<Award>>("awards")).First(x=>x.RequestId==id);
    await api.Send<object>($"awards/{a.Id}/payments",new{period=a.Start});
    await Payments();Snapshot("registry");
   }
   await ProfilePage();await Logout();
  }
 }
}
