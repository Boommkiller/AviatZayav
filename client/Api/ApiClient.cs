using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace Permaviat.Api;

/// <summary>
/// Подключение к серверу AviatZayav (api/v1). Запросы сгруппированы по разделам:
/// Auth, Services, Applications, Finance, Notifications.
/// </summary>
public class ApiClient
{
    readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(25) };

    public AuthApi Auth { get; }
    public ServicesApi Services { get; }
    public ApplicationsApi Applications { get; }
    public FinanceApi Finance { get; }
    public NotificationsApi Notifications { get; }

    public ApiClient()
    {
        var address = Environment.GetEnvironmentVariable("AVIAT_SERVER") ?? "http://127.0.0.1:5188";
        if (!Uri.TryCreate(address, UriKind.Absolute, out var root) || !(root.Scheme == "https" || root.IsLoopback && root.Scheme == "http"))
            throw new InvalidOperationException("Для подключения требуется HTTPS или локальный адрес.");
        http.BaseAddress = new Uri(root, "/api/v1/");

        Auth = new(this);
        Services = new(this);
        Applications = new(this);
        Finance = new(this);
        Notifications = new(this);
    }

    public void Authorize(string? token) =>
        http.DefaultRequestHeaders.Authorization = token == null ? null : new("Bearer", token);

    internal Task<T> Get<T>(string path) => Send<T>(HttpMethod.Get, path, null);
    internal Task<T> Post<T>(string path, object body) => Send<T>(HttpMethod.Post, path, body);
    internal Task<T> Patch<T>(string path, object body) => Send<T>(HttpMethod.Patch, path, body);

    async Task<T> Send<T>(HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body != null) request.Content = body as HttpContent ?? JsonContent.Create(body);

        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            string text = $"Сервер ответил {(int)response.StatusCode}. Повторите позже.";
            try
            {
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                if (json.RootElement.TryGetProperty("message", out var msg)) text = msg.GetString() ?? text;
                if (json.RootElement.TryGetProperty("traceId", out var trace)) text += "   •   " + trace.GetString();
            }
            catch (JsonException) { }
            throw new HttpRequestException(text, null, response.StatusCode);
        }

        if (typeof(T) == typeof(byte[])) return (T)(object)await response.Content.ReadAsByteArrayAsync();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    internal static async Task<MultipartFormDataContent> FileForm(string file)
    {
        if (new FileInfo(file).Length > 5242880) throw new InvalidOperationException("Размер файла превышает 5 МБ.");
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(file)), "file", "document" + Path.GetExtension(file));
        return form;
    }
}
