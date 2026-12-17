using System.ComponentModel;
namespace Permaviat.Models;
public class ViewModel:INotifyPropertyChanged {
 public event PropertyChangedEventHandler? PropertyChanged;
 string message="";
 public string Message{get=>message;set{message=value;PropertyChanged?.Invoke(this,new(nameof(Message)));}}
 public string Role="",Name="";
 public int Unread;
}
