using System.Windows;
namespace Permaviat;
public partial class App:Application{
 protected override async void OnStartup(StartupEventArgs e){
  base.OnStartup(e);
  if(e.Args is ["--verify",var path]){
   ShutdownMode=ShutdownMode.OnExplicitShutdown;
   try{await new MainWindow().Verify(path);Shutdown(0);}
   catch(Exception ex){System.IO.File.WriteAllText(System.IO.Path.Combine(path,"error.txt"),ex.ToString());Shutdown(1);}
   return;
  }
  try{new MainWindow().Show();}
  catch(Exception ex){MessageBox.Show(ex.GetBaseException().Message,"Permaviat");Shutdown(1);}
 }
}
