using System.Text.Json.Serialization;

namespace AviatZayav.Domain;

/// <summary>Пользователь: студент, сотрудник или бухгалтер.</summary>
public class User {
 /// <summary>Внутренний номер.</summary>
 public int Id {get;set;}
 /// <summary>Логин (у студента — email электронной приёмной).</summary>
 public required string Login {get;set;}
 [JsonIgnore] public string Hash {get;set;}="";
 /// <summary>ФИО.</summary>
 public required string Name {get;set;}
 /// <summary>Роль: student, staff или finance.</summary>
 public required string Role {get;set;}
 /// <summary>Номер анкеты студента в электронной приёмной.</summary>
 public string? ApplicantId {get;set;}
 /// <summary>Учебная группа.</summary>
 public int? GroupId {get;set;}
 /// <summary>Учебная группа.</summary>
 public StudyGroup? Group {get;set;}
 /// <summary>Последний подтверждённый статус студента.</summary>
 public bool? IsStudent {get;set;}
 /// <summary>Когда статус проверялся последний раз (UTC).</summary>
 public DateTime? CheckedAt {get;set;}
 /// <summary>Результат последней проверки статуса.</summary>
 public string? LastAttempt {get;set;}
}
