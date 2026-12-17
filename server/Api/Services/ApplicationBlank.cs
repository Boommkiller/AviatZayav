using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace AviatZayav.Api.Services;

/// <summary>
/// Заполнение бланков заявлений техникума (Templates/social.docx и Templates/aid.docx) данными
/// студента: ФИО, группа, дата, категория социальной стипендии или причина материальной помощи.
/// Студент печатает бланк, подписывает и прикладывает скан к заявлению.
/// </summary>
public static class ApplicationBlank
{
    public const string MimeType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    /// <summary>Категории получателей социальной стипендии (как в бланке).</summary>
    public static readonly string[] Categories =
    {
        "получивший государственную социальную помощь",
        "ребенок-инвалид",
        "инвалид 1-2 группы",
        "инвалид 3 группы",
        "ребенок-сирота/ребенок, оставшийся без попечения родителей",
        "потерявший в период обучения обоих родителей или единственного родителя"
    };

    const string CategoryPrefix = "Категория: ";

    static readonly string[] Months =
        { "января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря" };

    /// <summary>Категория, выбранная в форме: первая строка основания вида «Категория: …».</summary>
    public static string? CategoryOf(string reason)
    {
        var first = reason.Split('\n')[0].Trim();
        if (!first.StartsWith(CategoryPrefix)) return null;
        var value = first[CategoryPrefix.Length..].Trim();
        return Categories.FirstOrDefault(c => c.Equals(value, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Текст основания без строки категории.</summary>
    public static string CommentOf(string reason) =>
        CategoryOf(reason) == null ? reason.Trim() : string.Join('\n', reason.Split('\n').Skip(1)).Trim();

    public static byte[] Fill(int service, string fullName, string? group, string reason, DateOnly date)
    {
        if (service is not (2 or 3)) throw new Fault(404, "Для этой услуги бланк заявления не нужен.");

        var template = Path.Combine(AppContext.BaseDirectory, "Templates", service == 2 ? "social.docx" : "aid.docx");
        using var buffer = new MemoryStream();
        using (var file = File.OpenRead(template)) file.CopyTo(buffer);

        using (var doc = WordprocessingDocument.Open(buffer, true))
        {
            var body = doc.MainDocumentPart!.Document!.Body!;
            var category = CategoryOf(reason);
            bool dated = false;

            foreach (var p in body.Descendants<Paragraph>().ToList())
            {
                var text = p.InnerText.Trim();
                if (text.StartsWith("студента группы") && group != null)
                    Replace(p, "студента группы " + group);
                else if (text.StartsWith("Ф.И.О."))
                    Replace(p, "Ф.И.О. " + fullName);
                else if (service == 3 && text.StartsWith("Прошу Вас оказать материальную помощь в связи с"))
                    Replace(p, "Прошу Вас оказать материальную помощь в связи с " + CommentOf(reason).TrimEnd('.', ' ') + ".");
                else if (service == 2 && category != null && text.TrimEnd(';', '.').Equals(category, StringComparison.OrdinalIgnoreCase))
                    Highlight(p);
                else if (!dated && text.StartsWith("«_____»"))
                {
                    SetDate(p, date);
                    dated = true;
                }
            }
            doc.MainDocumentPart.Document!.Save();
        }
        return buffer.ToArray();
    }

    /// <summary>Заменяет текст абзаца, сохраняя оформление первого фрагмента.</summary>
    static void Replace(Paragraph p, string value)
    {
        var texts = p.Descendants<Text>().ToList();
        texts[0].Text = value;
        texts[0].Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve;
        foreach (var t in texts.Skip(1)) t.Text = "";
    }

    /// <summary>Подставляет дату вместо «_____» ______ 20___ г., поле подписи остаётся пустым.</summary>
    static void SetDate(Paragraph p, DateOnly date)
    {
        var texts = p.Descendants<Text>().ToList();
        var whole = texts[0].Text.Contains("г.");
        texts[0].Text = $"«{date.Day:00}» {Months[date.Month - 1]} {date.Year} г.";
        texts[0].Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve;
        if (whole) return;

        // Дата разбита на несколько фрагментов: очищаем их до «г.» включительно, линию подписи не трогаем
        foreach (var t in texts.Skip(1))
        {
            bool last = t.Text.Contains("г.");
            t.Text = "";
            if (last) break;
        }
    }

    /// <summary>Отмечает выбранную категорию полужирным шрифтом с подчёркиванием (пункты в бланке уже с ☐).</summary>
    static void Highlight(Paragraph p)
    {
        foreach (var run in p.Descendants<Run>())
        {
            var props = run.RunProperties ??= new RunProperties();
            props.Bold = new Bold();
            props.Underline = new Underline { Val = UnderlineValues.Single };
        }
    }
}
