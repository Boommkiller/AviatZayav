using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AviatZayav.Domain;

public class Request {
 public int Id {get;set;}
 public int StudentId {get;set;}
 public User Student {get;set;}=null!;
 public int ServiceId {get;set;}
 public Service Service {get;set;}=null!;
 public string Reason {get;set;}="";
 public string State {get;set;}="Черновик";
 public string Message {get;set;}="";
 public string Check {get;set;}="";
 [ConcurrencyCheck] public int Version {get;set;}=1;
 public DateTime Created {get;set;}=DateTime.UtcNow;
}
public class Attachment {
 public int Id {get;set;}
 public int RequestId {get;set;}
 [JsonIgnore] public Request Request {get;set;}=null!;
 public int Version {get;set;}
 public required string Mime {get;set;}
 [JsonIgnore] public string StorageKey {get;set;}=null!;
 public required string Digest {get;set;}
}
public class History {
 public int Id {get;set;}
 public int RequestId {get;set;}
 [JsonIgnore] public Request Request {get;set;}=null!;
 public int Version {get;set;}
 public required string State {get;set;}
 public required string Message {get;set;}
 public required string Check {get;set;}
 public DateTime Created {get;set;}=DateTime.UtcNow;
}
