// Проверки распознавания заявлений, правил и бланков.
//   dotnet run --project tests/Analysis                 — без сети, GigaChat имитируется
//   dotnet run --project tests/Analysis -- --live a.png [2|3] [ФИО]
//                                                        — настоящий GigaChat (ключ из user-secrets сервера)
using AviatZayav.Api.Services;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using System.Text;

if (args is ["--live", var file, ..])
{
    var service = args.Length > 2 ? int.Parse(args[2]) : 2;
    var owner = args.Length > 3 ? args[3] : "Иванов Иван Иванович";
    var live = new ConfigurationBuilder().AddUserSecrets("be911a52-4d87-4cc1-abed-f3ab6c506192").AddEnvironmentVariables().Build();
    var giga = new GigaChat(new HttpClient(GigaChat.Handler(live)) { Timeout = TimeSpan.FromSeconds(60) }, live);
    if (!giga.Enabled) throw new Exception("Нет GigaChat:AuthKey в user-secrets сервера");
    var bytes = await File.ReadAllBytesAsync(file);
    var mime = file.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
    var answer = await giga.AskAboutImage(Analysis.System, Analysis.Prompt, bytes, mime, CancellationToken.None);
    Console.WriteLine("Ответ GigaChat: " + answer);
    var extraction = Analysis.Parse(answer);
    Console.WriteLine("Распознано: " + extraction);
    Console.WriteLine("Маршрут: " + Rules.Document(service, owner, extraction));
    return;
}

void Check(bool ok, string what) { if (!ok) throw new Exception("FAIL " + what); }

// ---------- GigaChat через имитацию HTTP ----------
var config = new ConfigurationManager();
var handler = new FakeGigaChat();
var analysis = new Analysis(new GigaChat(new HttpClient(handler), config), config, NullLogger<Analysis>.Instance);
var scan = Path.GetTempFileName();
await File.WriteAllBytesAsync(scan, new byte[] { 1, 2, 3 });

Check(await analysis.Read(scan, "image/png") == null && handler.Calls.Count == 0, "без ключа запросов нет");
config["GigaChat:AuthKey"] = "test-only";
config["GigaChat:TimeoutSeconds"] = "5";

handler.Answer = """
    ```json
    {"kind":"social","fullName":"Иванов Иван Иванович","group":"ИСП-21-1","category":"инвалид 3 группы","reason":null,"date":"2026-12-17","signed":true,"confidence":0.93}
    ```
    """;
var read = await analysis.Read(scan, "image/png");
Check(read?.Kind == "social" && read.Category == "инвалид 3 группы" && read.Date == new DateOnly(2026, 12, 17), "разбор ответа в ```json");
Check(string.Join(",", handler.Calls) == "oauth,files,chat,delete", "порядок вызовов: " + string.Join(",", handler.Calls));
Check(handler.LastChat.Contains("\"attachments\":[\"file-1\"]") && handler.OAuthHeader == "Basic test-only" && handler.HasRqUid, "вложение, ключ и RqUID");

handler.Calls.Clear();
await analysis.Read(scan, "image/png");
Check(!handler.Calls.Contains("oauth"), "токен берётся из кэша");

foreach (var broken in new[] { "не JSON", "{}", "{\"kind\":" })
{
    handler.Answer = broken;
    var r = await analysis.Read(scan, "image/png");
    Check(Rules.Document(2, "Иванов Иван Иванович", r) == Rules.Manual, "ручная проверка при ответе: " + broken);
}
handler.Fail = true;
Check(await analysis.Read(scan, "image/png") == null, "ошибка HTTP → null");
Console.WriteLine("PASS GigaChat: без ключа, OAuth, загрузка, вложение, удаление файла, кэш токена, плохие ответы, сбой");

// ---------- Правила ----------
var today = new DateOnly(2026, 12, 17);
Extraction E(string kind = "social", string? name = "Иванов Иван Иванович", string? category = "ребенок-инвалид",
             string? reason = null, bool signed = true, double confidence = 0.95, int age = 0) =>
    new(kind, name, null, category, reason, today.AddDays(-age), signed, confidence);
string Mode(int service, Extraction e) => Rules.Document(service, "Иванов Иван Иванович", e, today).Mode;

Check(Mode(2, E()) == "Сверено", "соцстипендия сверена");
Check(Mode(3, E("aid", category: null, reason: "затопление")) == "Сверено", "матпомощь сверена");
Check(Mode(2, E(confidence: 0.3)) == "Ручная проверка", "неуверенно → сотрудник");
Check(Mode(2, E("other")) == "Ошибка документа", "не заявление");
Check(Mode(3, E()) == "Ошибка документа", "бланк другой услуги");
Check(Mode(2, E(signed: false)) == "Нет подписи", "без подписи");
Check(Mode(2, E(category: null)) == "Нет категории", "без категории");
Check(Mode(3, E("aid", category: null, reason: null)) == "Нет причины", "без причины");
Check(Mode(2, E(age: 90)) == "Устаревшее заявление", "старое заявление");
Check(Mode(2, E(name: "Петров Пётр")) == "Ручная проверка", "чужое ФИО → сотрудник");
Check(Rules.SamePerson("Иванов Иван Иванович", "иванов иван") && !Rules.SamePerson("Иванов Иван", "Иванов"), "сравнение ФИО");
Console.WriteLine("PASS правила: подпись, категория, причина, вид бланка, срок, ФИО, уверенность");

// ---------- Бланки ----------
string Text(byte[] docx)
{
    using var doc = WordprocessingDocument.Open(new MemoryStream(docx), false);
    return doc.MainDocumentPart!.Document.Body!.InnerText;
}
var social = Text(ApplicationBlank.Fill(2, "Иванов Иван Иванович", "ИСП-21-1", "Категория: инвалид 3 группы\nКомментарий", today));
Check(social.Contains("студента группы ИСП-21-1") && social.Contains("Ф.И.О. Иванов Иван Иванович"), "ФИО и группа в бланке");
var socialDoc = ApplicationBlank.Fill(2, "Иванов Иван Иванович", null, "Категория: инвалид 3 группы", today);
using (var marked = WordprocessingDocument.Open(new MemoryStream(socialDoc), false))
{
    var bold = marked.MainDocumentPart!.Document.Body!.Descendants<DocumentFormat.OpenXml.Wordprocessing.Run>()
        .Where(r => r.RunProperties?.Bold != null && r.RunProperties.Underline != null).Select(r => r.InnerText);
    Check(string.Concat(bold) == "инвалид 3 группы;", "выделена только выбранная категория: " + string.Concat(bold));
}
Check(social.Contains("«17» декабря 2026 г."), "дата в бланке");
var aid = Text(ApplicationBlank.Fill(3, "Иванов Иван Иванович", null, "затоплением квартиры", today));
Check(aid.Contains("в связи с затоплением квартиры.") && aid.Contains("студента группы ___"), "причина в бланке матпомощи");
Check(social.Contains("2026 г.__________________") && aid.Contains("2026 г.__________________"), "линия подписи после даты сохранена");
Check(ApplicationBlank.CategoryOf("Категория: ребенок-инвалид\nтекст") == "ребенок-инвалид" && ApplicationBlank.CommentOf("Категория: ребенок-инвалид\nтекст") == "текст", "разбор основания");
Console.WriteLine("PASS бланки: соцстипендия и материальная помощь");

class FakeGigaChat : HttpMessageHandler
{
    public List<string> Calls = new();
    public string Answer = "{}", LastChat = "", OAuthHeader = "";
    public bool HasRqUid, Fail;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken cancel)
    {
        if (Fail) return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        var path = req.RequestUri!.AbsolutePath;
        string body;
        if (path.EndsWith("/oauth"))
        {
            Calls.Add("oauth");
            OAuthHeader = req.Headers.Authorization!.ToString();
            HasRqUid = req.Headers.Contains("RqUID");
            body = $$"""{"access_token":"t","expires_at":{{DateTimeOffset.UtcNow.AddMinutes(30).ToUnixTimeMilliseconds()}}}""";
        }
        else if (path.EndsWith("/files")) { Calls.Add("files"); body = """{"id":"file-1"}"""; }
        else if (path.EndsWith("/delete")) { Calls.Add("delete"); body = """{"deleted":true}"""; }
        else
        {
            Calls.Add("chat");
            LastChat = await req.Content!.ReadAsStringAsync(cancel);
            body = System.Text.Json.JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content = Answer } } } });
        }
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
