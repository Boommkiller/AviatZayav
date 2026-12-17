using System.Net.Http.Headers;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AviatZayav.Api.Services;

/// <summary>
/// Клиент GigaChat API (Сбер). Настройки секции GigaChat:
/// AuthKey — ключ авторизации (Base64 от Client ID:Client Secret), хранится в user-secrets;
/// Scope — GIGACHAT_API_PERS; Model — модель с поддержкой изображений;
/// OAuthUrl и BaseUrl — адреса API; RootCertificate — корневой сертификат Минцифры.
/// </summary>
public class GigaChat(HttpClient http, IConfiguration cfg)
{
    record TokenReply([property: JsonPropertyName("access_token")] string AccessToken,
                      [property: JsonPropertyName("expires_at")] long ExpiresAt);
    record FileReply(string Id);
    record Message(string Role, string Content, string[]? Attachments = null);
    record Choice(Message Message);
    record CompletionReply(Choice[] Choices);

    static readonly SemaphoreSlim tokenLock = new(1, 1);
    static (string Value, DateTimeOffset Until)? token;

    static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public bool Enabled => !string.IsNullOrWhiteSpace(cfg["GigaChat:AuthKey"]);

    string Model => cfg["GigaChat:Model"] ?? "GigaChat-2-Max";
    Uri Base => new((cfg["GigaChat:BaseUrl"] ?? "https://gigachat.devices.sberbank.ru/api/v1").TrimEnd('/') + "/");

    /// <summary>Отправляет изображение и текстовый запрос, возвращает ответ модели.</summary>
    public async Task<string> AskAboutImage(string system, string prompt, byte[] image, string mime, CancellationToken cancel)
    {
        var fileId = await Upload(image, mime, cancel);
        try
        {
            return await Complete(new Message[]
            {
                new("system", system),
                new("user", prompt, new[] { fileId })
            }, cancel);
        }
        finally
        {
            await Delete(fileId);
        }
    }

    /// <summary>Текстовый запрос без вложений.</summary>
    public Task<string> Ask(string system, string prompt, CancellationToken cancel) =>
        Complete(new Message[] { new("system", system), new("user", prompt) }, cancel);

    async Task<string> Complete(Message[] messages, CancellationToken cancel)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, new Uri(Base, "chat/completions"))
        {
            Content = JsonContent.Create(new { model = Model, messages, temperature = 0.1, stream = false }, options: json)
        };
        req.Headers.Authorization = new("Bearer", await Token(cancel));
        using var res = await http.SendAsync(req, cancel);
        res.EnsureSuccessStatusCode();
        var reply = await res.Content.ReadFromJsonAsync<CompletionReply>(json, cancel);
        return reply?.Choices.FirstOrDefault()?.Message.Content ?? throw new InvalidOperationException("Пустой ответ GigaChat.");
    }

    async Task<string> Upload(byte[] image, string mime, CancellationToken cancel)
    {
        using var form = new MultipartFormDataContent();
        var part = new ByteArrayContent(image);
        part.Headers.ContentType = new MediaTypeHeaderValue(mime);
        form.Add(part, "file", mime == "image/png" ? "scan.png" : "scan.jpg");
        form.Add(new StringContent("general"), "purpose");

        using var req = new HttpRequestMessage(HttpMethod.Post, new Uri(Base, "files")) { Content = form };
        req.Headers.Authorization = new("Bearer", await Token(cancel));
        using var res = await http.SendAsync(req, cancel);
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<FileReply>(json, cancel))?.Id
               ?? throw new InvalidOperationException("GigaChat не вернул идентификатор файла.");
    }

    /// <summary>Скан не хранится в GigaChat дольше, чем нужно для распознавания.</summary>
    async Task Delete(string fileId)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var req = new HttpRequestMessage(HttpMethod.Post, new Uri(Base, $"files/{fileId}/delete"));
            req.Headers.Authorization = new("Bearer", await Token(timeout.Token));
            using var _ = await http.SendAsync(req, timeout.Token);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException) { }
    }

    /// <summary>Токен доступа живёт 30 минут, обновляется заранее.</summary>
    async Task<string> Token(CancellationToken cancel)
    {
        if (token is { } t && t.Until > DateTimeOffset.UtcNow.AddMinutes(1)) return t.Value;
        await tokenLock.WaitAsync(cancel);
        try
        {
            if (token is { } again && again.Until > DateTimeOffset.UtcNow.AddMinutes(1)) return again.Value;

            using var req = new HttpRequestMessage(HttpMethod.Post, cfg["GigaChat:OAuthUrl"] ?? "https://ngw.devices.sberbank.ru:9443/api/v2/oauth")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["scope"] = cfg["GigaChat:Scope"] ?? "GIGACHAT_API_PERS" })
            };
            req.Headers.Authorization = new("Basic", cfg["GigaChat:AuthKey"]);
            req.Headers.Add("RqUID", Guid.NewGuid().ToString());
            req.Headers.Accept.Add(new("application/json"));

            using var res = await http.SendAsync(req, cancel);
            res.EnsureSuccessStatusCode();
            var reply = await res.Content.ReadFromJsonAsync<TokenReply>(json, cancel)
                        ?? throw new InvalidOperationException("Пустой ответ OAuth GigaChat.");
            token = (reply.AccessToken, DateTimeOffset.FromUnixTimeMilliseconds(reply.ExpiresAt));
            return reply.AccessToken;
        }
        finally
        {
            tokenLock.Release();
        }
    }

    /// <summary>
    /// Обработчик HTTPS: стандартная проверка, а если цепочка не строится — проверка по корневому
    /// сертификату Минцифры из файла (без установки в систему). Имя хоста проверяется всегда.
    /// </summary>
    public static HttpClientHandler Handler(IConfiguration cfg)
    {
        var path = cfg["GigaChat:RootCertificate"] ?? Path.Combine(AppContext.BaseDirectory, "Certificates", "russian_trusted_root_ca.cer");
        X509Certificate2? root = File.Exists(path) ? new X509Certificate2(path) : null;

        return new HttpClientHandler
        {
            AllowAutoRedirect = false,
            ServerCertificateCustomValidationCallback = (_, cert, chain, errors) =>
            {
                if (errors == SslPolicyErrors.None) return true;
                if (errors != SslPolicyErrors.RemoteCertificateChainErrors || cert == null || root == null) return false;

                using var custom = new X509Chain();
                custom.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                custom.ChainPolicy.CustomTrustStore.Add(root);
                custom.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                if (chain != null)
                    foreach (var element in chain.ChainElements)
                        custom.ChainPolicy.ExtraStore.Add(element.Certificate);
                return custom.Build(cert);
            }
        };
    }
}
