namespace AviatZayav.Api.Services;

public record RouteResult(string Mode, string Text, bool Fix = false);

/// <summary>Правила маршрутизации заявления по результату распознавания документа.</summary>
public static class Rules
{
    public static readonly RouteResult Manual =
        new("Ручная проверка", "Документ проверит сотрудник. Повторно отправлять заявление не нужно.");

    static string Normal(string text) =>
        string.Join(" ", text.ToUpperInvariant().Replace('Ё', 'Е').Split(' ', StringSplitOptions.RemoveEmptyEntries));

    public static RouteResult Document(int service, string owner, Extraction? e)
    {
        if (e == null || e.Confidence is < 0.9 or > 1 || !double.IsFinite(e.Confidence) ||
            string.IsNullOrWhiteSpace(e.FullName) || Normal(owner) != Normal(e.FullName) ||
            e.Kind is not ("social" or "aid" or "grades"))
            return Manual;

        if (e.Kind != (service == 2 ? "social" : "aid"))
            return new("Ошибка документа", "Неверный вид документа. Замените вложение согласно требованиям услуги.", true);
        if (service == 2 && e.ValidUntil == null)
            return Manual;
        if (e.ValidUntil < DateOnly.FromDateTime(DateTime.Today))
            return new("Срок истёк", "Срок справки истёк. Приложите действующий документ.", true);

        return new("Сверено", "Предварительная проверка пройдена. Ожидается решение сотрудника.");
    }
}
