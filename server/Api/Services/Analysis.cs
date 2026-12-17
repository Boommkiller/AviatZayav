using System.Text.Json;

namespace AviatZayav.Api.Services;

/// <summary>Поля, распознанные на скане заявления.</summary>
public record Extraction(string? Kind, string? FullName, string? Group, string? Category, string? Reason,
                         DateOnly? Date, bool? Signed, double Confidence);

/// <summary>
/// Распознавание скана заявления (бланки на социальную стипендию и материальную помощь) через GigaChat.
/// Без ключа GigaChat, при ошибке сети, задержке или непонятном ответе возвращает null — заявление
/// уходит на ручную проверку сотрудником.
/// </summary>
public class Analysis(GigaChat giga, IConfiguration cfg, ILogger<Analysis> log)
{
    record Raw(string? Kind, string? FullName, string? Group, string? Category, string? Reason,
               string? Date, bool? Signed, double? Confidence);

    public const string System =
        "Ты помощник учебной части КГАПОУ «Авиатехникум». Ты читаешь сканы заявлений студентов " +
        "и возвращаешь только JSON-объект без пояснений и без разметки Markdown.";

    public const string Prompt = """
        На изображении — скан заявления студента. Верни JSON с полями:
        "kind": "social" — заявление о назначении социальной стипендии, "aid" — заявление об оказании материальной помощи, "other" — любой другой документ;
        "fullName": ФИО студента из строки «Ф.И.О.» так, как оно написано, или null;
        "group": группа из строки «студента группы» или null;
        "category": для социальной стипендии — отмеченная категория из списка: получивший государственную социальную помощь; ребенок-инвалид; инвалид 1-2 группы; инвалид 3 группы; ребенок-сирота/ребенок, оставшийся без попечения родителей; потерявший в период обучения обоих родителей или единственного родителя. Если категория не отмечена или это не социальная стипендия — null;
        "reason": для материальной помощи — причина после слов «в связи с», иначе null;
        "date": дата заполнения заявления в формате ГГГГ-ММ-ДД или null;
        "signed": true, если рядом с датой есть подпись студента, иначе false;
        "confidence": число от 0 до 1 — насколько уверенно прочитан документ.
        """;

    public async Task<Extraction?> Read(string path, string mime)
    {
        if (!giga.Enabled) return null;
        try
        {
            var seconds = int.TryParse(cfg["GigaChat:TimeoutSeconds"], out var s) ? s : 40;
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
            var answer = await giga.AskAboutImage(System, Prompt, await File.ReadAllBytesAsync(path, timeout.Token), mime, timeout.Token);
            return Parse(answer);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            log.LogWarning("GigaChat: {Type} {Message}", e.GetType().Name, e.Message);
            return null;
        }
    }

    /// <summary>Достаёт JSON из ответа модели (в том числе обёрнутый в ```json ... ```).</summary>
    public static Extraction? Parse(string answer)
    {
        int start = answer.IndexOf('{'), end = answer.LastIndexOf('}');
        if (start < 0 || end <= start) return null;
        try
        {
            var raw = JsonSerializer.Deserialize<Raw>(answer[start..(end + 1)], new JsonSerializerOptions(JsonSerializerDefaults.Web));
            if (raw == null) return null;
            DateOnly? date = DateOnly.TryParse(raw.Date, out var d) ? d : null;
            return new(raw.Kind?.Trim().ToLowerInvariant(), Blank(raw.FullName), Blank(raw.Group), Blank(raw.Category),
                       Blank(raw.Reason), date, raw.Signed, raw.Confidence ?? 0);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) || s.Trim().Trim('_') == "" ? null : s.Trim();
}
