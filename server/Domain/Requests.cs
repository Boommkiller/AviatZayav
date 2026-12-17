using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AviatZayav.Domain;

/// <summary>Заявление студента.</summary>
public class Request {
 /// <summary>Номер заявления.</summary>
 public int Id {get;set;}
 /// <summary>Студент.</summary>
 public int StudentId {get;set;}
 public User Student {get;set;}=null!;
 /// <summary>Услуга.</summary>
 public int ServiceId {get;set;}
 public Service Service {get;set;}=null!;
 /// <summary>Основание (для соцстипендии первая строка — «Категория: …»).</summary>
 public string Reason {get;set;}="";
 /// <summary>Статус: Черновик, На доработке, На рассмотрении, Одобрено, Отклонено.</summary>
 public string State {get;set;}="Черновик";
 /// <summary>Последнее пояснение для студента.</summary>
 public string Message {get;set;}="";
 /// <summary>Результат предварительной проверки: Сверено, Ручная проверка, Нет подписи и т. п..</summary>
 public string Check {get;set;}="";
 /// <summary>Версия для защиты от одновременных изменений.</summary>
 [ConcurrencyCheck] public int Version {get;set;}=1;
 /// <summary>Дата создания (UTC).</summary>
 public DateTime Created {get;set;}=DateTime.UtcNow;
}
/// <summary>Скан, приложенный к заявлению.</summary>
public class Attachment {
 /// <summary>documentId для скачивания.</summary>
 public int Id {get;set;}
 /// <summary>Заявление.</summary>
 public int RequestId {get;set;}
 [JsonIgnore] public Request Request {get;set;}=null!;
 /// <summary>Версия заявления после загрузки.</summary>
 public int Version {get;set;}
 /// <summary>Тип файла: image/png или image/jpeg.</summary>
 public required string Mime {get;set;}
 [JsonIgnore] public string StorageKey {get;set;}=null!;
 /// <summary>SHA-256 содержимого.</summary>
 public required string Digest {get;set;}
}
/// <summary>Запись истории статусов заявления.</summary>
public class History {
 /// <summary>Номер записи.</summary>
 public int Id {get;set;}
 /// <summary>Заявление.</summary>
 public int RequestId {get;set;}
 [JsonIgnore] public Request Request {get;set;}=null!;
 /// <summary>Версия заявления.</summary>
 public int Version {get;set;}
 /// <summary>Новый статус.</summary>
 public required string State {get;set;}
 /// <summary>Пояснение.</summary>
 public required string Message {get;set;}
 /// <summary>Результат проверки.</summary>
 public required string Check {get;set;}
 /// <summary>Время (UTC).</summary>
 public DateTime Created {get;set;}=DateTime.UtcNow;
}
