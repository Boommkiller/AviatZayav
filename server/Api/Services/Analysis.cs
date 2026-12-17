using System.Net.Http.Headers;

namespace AviatZayav.Api.Services;

public record Extraction(string? Kind, string? FullName, DateOnly? ValidUntil, double Confidence);

/// <summary>Распознавание скана через внешний адаптер. Без настроек возвращает null (ручная проверка).</summary>
public class Analysis(HttpClient http, IConfiguration cfg)
{
    public async Task<Extraction?> Read(string path, string mime)
    {
        if (!bool.TryParse(cfg["Analysis:Enabled"], out var on) || !on ||
            !Uri.TryCreate(cfg["Analysis:Endpoint"], UriKind.Absolute, out var url) ||
            url.Scheme != "https" || string.IsNullOrWhiteSpace(cfg["Analysis:Key"]))
            return null;

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cfg["Analysis:Key"]);

            var form = new MultipartFormDataContent();
            req.Content = form;
            var part = new StreamContent(File.OpenRead(path));
            part.Headers.ContentType = new MediaTypeHeaderValue(mime);
            form.Add(part, "file", mime == "image/png" ? "scan.png" : "scan.jpg");

            using var result = await http.SendAsync(req, timeout.Token);
            if (!result.IsSuccessStatusCode) return null;
            return await result.Content.ReadFromJsonAsync<Extraction>(timeout.Token);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return null;
        }
    }
}
