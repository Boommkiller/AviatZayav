namespace AviatZayav.Api.Services;

public record RouteResult(string Mode, string Text, bool Fix = false);

/// <summary>
/// Правила предварительной проверки скана заявления. Возврат на доработку — только при явной
/// ошибке оформления; сомнительные случаи уходят сотруднику. Окончательное решение за сотрудником.
/// </summary>
public static class Rules
{
    public static readonly RouteResult Manual =
        new("Ручная проверка", "Документ проверит сотрудник. Повторно отправлять заявление не нужно.");

    static RouteResult Fix(string mode, string text) => new(mode, text, true);

    static string[] Words(string text) =>
        text.ToUpperInvariant().Replace('Ё', 'Е').Replace('.', ' ')
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>ФИО совпадают, если все слова более короткой записи есть в более длинной.</summary>
    public static bool SamePerson(string a, string b)
    {
        var (x, y) = (Words(a), Words(b));
        if (x.Length == 0 || y.Length == 0) return false;
        var (shorter, longer) = x.Length <= y.Length ? (x, y) : (y, x);
        return shorter.Length >= 2 && shorter.All(longer.Contains);
    }

    public static RouteResult Document(int service, string owner, Extraction? e, DateOnly? today = null)
    {
        var now = today ?? DateOnly.FromDateTime(DateTime.Today);

        if (e == null || !double.IsFinite(e.Confidence) || e.Confidence is < 0.6 or > 1)
            return Manual;
        if (e.Kind is not ("social" or "aid"))
            return Fix("Ошибка документа", "Приложите скан заявления по форме техникума. Бланк можно скачать в форме заявления.");
        if (e.Kind != (service == 2 ? "social" : "aid"))
            return Fix("Ошибка документа", "Заявление оформлено на другую услугу. Скачайте нужный бланк и замените вложение.");
        if (e.Signed != true)
            return Fix("Нет подписи", "Заявление не подписано. Подпишите его и загрузите скан снова.");
        if (service == 2 && e.Category == null)
            return Fix("Нет категории", "Отметьте в заявлении категорию получателя социальной стипендии.");
        if (service == 3 && e.Reason == null)
            return Fix("Нет причины", "Укажите в заявлении причину обращения за материальной помощью.");
        if (e.Date is { } date && date < now.AddDays(-60))
            return Fix("Устаревшее заявление", "Заявление датировано более двух месяцев назад. Заполните новое.");
        if (e.FullName == null || !SamePerson(owner, e.FullName))
            return new("Ручная проверка", "ФИО в заявлении не совпало с профилем, его сверит сотрудник.");

        var details = service == 2 ? $"категория «{e.Category}»" : $"причина «{e.Reason}»";
        return new("Сверено", $"Предварительная проверка пройдена: {details}. Ожидается решение сотрудника.");
    }
}
