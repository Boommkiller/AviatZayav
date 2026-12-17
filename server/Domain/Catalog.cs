namespace AviatZayav.Domain;

/// <summary>Услуга: вид стипендии или помощи.</summary>
public class Service {
 /// <summary>Номер: 1 — академическая, 2 — социальная стипендия, 3 — материальная помощь.</summary>
 public int Id {get;set;}
 /// <summary>Название.</summary>
 public required string Title {get;set;}
 /// <summary>Что нужно для подачи заявления.</summary>
 public required string Requirement {get;set;}
}
