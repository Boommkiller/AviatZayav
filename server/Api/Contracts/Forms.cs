namespace AviatZayav.Api.Contracts;

/// <summary>Тела запросов REST API (api/v1).</summary>
public record LoginForm(string Login, string Password);

public record DraftForm(int ServiceId, string Reason, int Version = 0);

public record VersionForm(int Version);

public record DecisionForm(int Version, string State, string Comment, decimal Amount, DateOnly Start, DateOnly End);

public record PeriodForm(DateOnly Period);
