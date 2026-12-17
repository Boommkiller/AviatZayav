using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Permaviat;

public partial class MainWindow
{
    /// <summary>Категории получателей социальной стипендии (как в бланке техникума).</summary>
    static readonly string[] Categories =
    {
        "получивший государственную социальную помощь",
        "ребенок-инвалид",
        "инвалид 1-2 группы",
        "инвалид 3 группы",
        "ребенок-сирота/ребенок, оставшийся без попечения родителей",
        "потерявший в период обучения обоих родителей или единственного родителя"
    };

    const string CategoryPrefix = "Категория: ";

    /// <summary>
    /// Форма заявления. Для социальной стипендии и материальной помощи студент скачивает бланк,
    /// заполненный его данными, подписывает и прикладывает скан — сервер проверяет его через GigaChat.
    /// </summary>
    async Task Form(int id, Case? existing = null)
    {
        var service = await api.Services.Requirements(id);
        Shell(id == 3 ? "Материальная помощь" : "Стипендии");

        // Основание: для соцстипендии первая строка — выбранная категория
        var saved = existing?.Reason ?? "";
        var lines = saved.Split('\n');
        string? savedCategory = lines[0].StartsWith(CategoryPrefix) ? lines[0][CategoryPrefix.Length..].Trim() : null;
        var comment = savedCategory != null ? string.Join('\n', lines.Skip(1)).Trim() : saved;

        var category = new ComboBox { ItemsSource = Categories, SelectedItem = savedCategory, Padding = new(8), Margin = new(0, 4, 0, 10) };
        var reason = new TextBox { Text = comment, Height = 105, TextWrapping = TextWrapping.Wrap, MaxLength = 1400, AcceptsReturn = true };

        var hint = Txt(existing == null ? "Файл не выбран" : "Без замены сохраняется последнее вложение.", 14, Muted);
        string? file = null;
        var choose = Link("Выбрать скан", () =>
        {
            var dlg = new OpenFileDialog { Filter = "Изображение|*.png;*.jpg;*.jpeg" };
            if (dlg.ShowDialog() == true) { file = dlg.FileName; hint.Text = dlg.SafeFileName; }
            return Task.CompletedTask;
        });

        var pane = Stack(H(service.Title), Txt(service.Requirement));
        if (id == 2) pane.Children.Add(Stack(Txt("Категория получателя", 15, Muted), category));
        pane.Children.Add(Stack(Txt(id == 3 ? "Причина обращения (попадёт в бланк после слов «в связи с»)" : "Основание или комментарий", 15, Muted), reason));

        Change? draft = existing == null ? null : new(existing.Id, existing.Version, null);

        string Reason()
        {
            if (id == 2 && category.SelectedItem is not string selected) throw new InvalidOperationException("Выберите категорию получателя.");
            if (string.IsNullOrWhiteSpace(reason.Text) && id != 2) throw new InvalidOperationException("Укажите основание.");
            var text = reason.Text.Trim();
            return id == 2 ? $"{CategoryPrefix}{category.SelectedItem}\n{text}".Trim() : text;
        }

        async Task Blank()
        {
            draft = await api.Applications.SaveDraft(id, Reason(), draft);
            var bytes = await api.Applications.Blank(draft.Id);
            var dlg = new SaveFileDialog { FileName = $"Заявление_{draft.Id}.docx", Filter = "Документ Word|*.docx" };
            if (dlg.ShowDialog() != true) return;
            await File.WriteAllBytesAsync(dlg.FileName, bytes);
            Process.Start(new ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
            hint.Text = "Распечатайте бланк, подпишите и приложите скан.";
        }

        async Task Save(bool submit)
        {
            draft = await api.Applications.SaveDraft(id, Reason(), draft);
            if (file != null) { draft = await api.Applications.Upload(draft, file); file = null; hint.Text = "Документ загружен"; }
            if (submit) await api.Applications.Submit(draft);
            await Details(draft.Id);
        }

        if (id != 1)
            pane.Children.Add(Stack(
                Row(Link("Скачать бланк заявления", Blank), choose, hint),
                Txt("1. Скачайте бланк — он заполнен вашими данными.  2. Распечатайте и подпишите.  3. Приложите скан или фото (JPG/PNG до 5 МБ). " +
                    "Скан проверит GigaChat, спорные случаи — сотрудник.", 13, Muted)));

        pane.Children.Add(Row(Btn("Отправить заявление", () => Save(true)), Link("Сохранить черновик", () => Save(false)), Link("К заявлениям", Cases)));
        Page(Card(pane, 30));
    }
}
