namespace AviatZayav.Api.Contracts;

/// <summary>Данные для входа.</summary>
/// <param name="Login">Email студента (электронная приёмная) или логин сотрудника: staff, finance.</param>
/// <param name="Password">Пароль.</param>
public record LoginForm(string Login, string Password);

/// <summary>Черновик заявления.</summary>
/// <param name="ServiceId">Услуга: 1 — академическая стипендия, 2 — социальная стипендия, 3 — материальная помощь.</param>
/// <param name="Reason">Основание, до 1500 символов. Для социальной стипендии первая строка — «Категория: …».</param>
/// <param name="Version">Текущая версия заявления (нужна при изменении, при создании не указывается).</param>
public record DraftForm(int ServiceId, string Reason, int Version = 0);

/// <summary>Версия заявления для защиты от одновременных изменений.</summary>
/// <param name="Version">Текущая version из последнего ответа сервера.</param>
public record VersionForm(int Version);

/// <summary>Решение сотрудника.</summary>
/// <param name="Version">Текущая версия заявления.</param>
/// <param name="State">Одобрено, Отклонено или На доработке.</param>
/// <param name="Comment">Комментарий для студента, обязателен.</param>
/// <param name="Amount">Сумма в рублях при одобрении (до 2 знаков после запятой).</param>
/// <param name="Start">Начало выплат (для материальной помощи — дата разовой выплаты).</param>
/// <param name="End">Окончание выплат (для материальной помощи не учитывается).</param>
public record DecisionForm(int Version, string State, string Comment, decimal Amount, DateOnly Start, DateOnly End);

/// <summary>Период начисления.</summary>
/// <param name="Period">Любая дата внутри периода назначения; стипендия начисляется за весь месяц этой даты.</param>
public record PeriodForm(DateOnly Period);
