using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
namespace Permaviat;
public partial class MainWindow{
 const string Student="student@demo.test";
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
  foreach(var login in new[]{Student,"staff","finance",Student}){
   var s=await api.Auth.Login(login,"Demo-2026!");vm.Role=s.User.Role;vm.Name=s.User.Name;
   await Landing();Snapshot(id!=0&&login==Student?"result":login==Student?"student":login);
   if(login==Student){
    if(id==0){
     var a=await api.Applications.SaveDraft(3,"Учебный пример. Замена учебников после затопления.",null);
     id=a.Id;
     a=await api.Applications.Upload(a,Path.Combine(path,"login.png"));
     await api.Applications.Submit(a);
     await Details(id);Snapshot("manual");
    }else{
     var board=await api.Notifications.Dashboard();
     if(board.Payments.Count==0||board.Unread==0)throw new InvalidOperationException("Dashboard mismatch");
     Snapshot("wide",1510,960);
    }
    await Form(2);Snapshot("form");
    await Messages();await Services(-1);await Cases();await Payments();
   }
   if(login=="staff"){
    var row=(await api.Applications.Get(id)).Item;
    if(row.Check!="Ручная проверка")throw new InvalidOperationException("Manual fallback missing");
    await Details(id);Snapshot("decision");
    await api.Applications.Decide(id,row.Version,"Одобрено","Учебный пример",12500,new DateOnly(2026,12,15),new DateOnly(2026,12,15));
   }
   if(login=="finance"){
    var a=(await api.Finance.Awards()).First(x=>x.RequestId==id);
    await api.Finance.Accrue(a.Id,a.Start);
    await Payments();Snapshot("registry");
   }
   await ProfilePage();await Logout();
  }
 }
}
