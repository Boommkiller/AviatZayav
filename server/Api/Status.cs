public record StatusReply(string ApplicantId,bool? IsStudent);
public static class DemoStatus {
 public static StatusReply? Get(string id)=>id switch{
  "A-104" or "A-105"=>new(id,true),"A-106"=>new(id,false),"A-107"=>new(id,null),_=>null};
}
