using System.IO;
namespace Permaviat;
static class Diagnostics{
 public static void Save(Exception e){
  try{
   var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AviatZayav","logs");Directory.CreateDirectory(dir);
   File.AppendAllText(Path.Combine(dir,"client.log"),$"{DateTime.UtcNow:O} {e.GetType().Name}\n");
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
}
