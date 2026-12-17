using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AviatZayav.Domain;

public class Award {
 public int Id {get;set;}
 public int RequestId {get;set;}
 public Request Request {get;set;}=null!;
 public decimal Amount {get;set;}
 public DateOnly Start {get;set;}
 public DateOnly End {get;set;}
}
public class Payment {
 public int Id {get;set;}
 public int AwardId {get;set;}
 public Award Award {get;set;}=null!;
 public DateOnly Period {get;set;}
 [ConcurrencyCheck] public bool Paid {get;set;}
 public DateTime? PaidAt {get;set;}
}
/// <summary>Уведомление студенту.</summary>
public class Notice {
 /// <summary>Номер уведомления.</summary>
 public int Id {get;set;}
 /// <summary>Студент.</summary>
 public int StudentId {get;set;}
 /// <summary>Заявление, к которому относится уведомление.</summary>
 public int RequestId {get;set;}
 [JsonIgnore] public Request Request {get;set;}=null!;
 /// <summary>Текст.</summary>
 public required string Text {get;set;}
 /// <summary>Время (UTC).</summary>
 public DateTime Created {get;set;}=DateTime.UtcNow;
 /// <summary>Прочитано.</summary>
 public bool Read {get;set;}
}
public class Audit {
 public int Id {get;set;}
 public int UserId {get;set;}
 public required string Action {get;set;}
 public required string Trace {get;set;}
 public int RequestId {get;set;}
 public DateTime Created {get;set;}=DateTime.UtcNow;
}
