using System.Text.Json.Serialization;

namespace AviatZayav.Domain;

public class User {
 public int Id {get;set;}
 public required string Login {get;set;}
 [JsonIgnore] public string Hash {get;set;}="";
 public required string Name {get;set;}
 public required string Role {get;set;}
 public string? ApplicantId {get;set;}
 public int? GroupId {get;set;}
 public StudyGroup? Group {get;set;}
 public bool? IsStudent {get;set;}
 public DateTime? CheckedAt {get;set;}
 public string? LastAttempt {get;set;}
}
