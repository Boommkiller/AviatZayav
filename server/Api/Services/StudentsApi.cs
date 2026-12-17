using System.Net;
using System.Net.Http.Headers;

namespace AviatZayav.Api.Services;

/// <summary>Пользователь внешней системы «Электронная приёмная» (UserSummaryDto).</summary>
public record ExternalUser(int Id, string? Email, string? DisplayName, int? ApplicantId, bool? IsStudent);

/// <summary>Ответ входа во внешнюю систему (AuthResponseDto).</summary>
public record ExternalLogin(string? Token, DateTime ExpiresAt, ExternalUser? User);

record ExternalGroup(int StudentId, int? GroupId, string? GroupName);

/// <summary>
/// Данные о студентах из API электронной приёмной (настройка StudentsApi:BaseUrl).
/// Студент входит своими email и паролем, статус берётся из поля isStudent.
/// </summary>
public class StudentsApi(HttpClient http, IConfiguration cfg)
{
    public const string DefaultBaseUrl = "https://lx7dfnh2-5080.euw.devtunnels.ms";

    /// <summary>Демо-режим: студенты берутся из DemoStudents, внешняя система не нужна.</summary>
    public bool Demo => string.Equals(cfg["StudentsApi:Mode"], "Demo", StringComparison.OrdinalIgnoreCase);

    string DemoPassword => cfg["DemoPassword"] ?? "Demo-2026!";

    Uri Root
    {
        get
        {
            var address = cfg["StudentsApi:BaseUrl"] ?? DefaultBaseUrl;
            if (!Uri.TryCreate(address, UriKind.Absolute, out var root) ||
                (root.Scheme != "https" && !(root.IsLoopback && root.Scheme == "http")))
                throw new Fault(503, "Проверьте адрес API студентов (StudentsApi:BaseUrl).");
            return root;
        }
    }

    /// <summary>Вход по email и паролю. null — неверные данные.</summary>
    public async Task<ExternalLogin?> Login(string email, string password)
    {
        if (Demo) return DemoStudents.Login(email, password, DemoPassword);
        using var response = await Send(HttpMethod.Post, "/api/Auth/login", null, JsonContent.Create(new { email, password }));
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized) return null;
        if (response.StatusCode == HttpStatusCode.Forbidden) throw new Fault(403, "Учётная запись в электронной приёмной заблокирована.");
        if (!response.IsSuccessStatusCode) throw Unavailable();
        var login = await response.Content.ReadFromJsonAsync<ExternalLogin>();
        return login?.Token == null || login.User == null ? throw Unavailable() : login;
    }

    /// <summary>Актуальные данные пользователя по его токену. null — токен истёк.</summary>
    public async Task<ExternalUser?> Me(string token)
    {
        if (Demo) return DemoStudents.Me(token);
        using var response = await Send(HttpMethod.Get, "/api/Auth/me", token);
        if (response.StatusCode == HttpStatusCode.Unauthorized) return null;
        if (!response.IsSuccessStatusCode) throw Unavailable();
        return await response.Content.ReadFromJsonAsync<ExternalUser>() ?? throw Unavailable();
    }

    /// <summary>Название группы. Требует служебный токен StudentsApi:ServiceToken (роль Officer или Admin).</summary>
    public async Task<string?> GroupName(int applicantId)
    {
        if (Demo) return DemoStudents.GroupName(applicantId);
        if (cfg["StudentsApi:ServiceToken"] is not { Length: > 0 } token) return null;
        try
        {
            using var response = await Send(HttpMethod.Get, $"/api/Students/{applicantId}/group", token);
            if (!response.IsSuccessStatusCode) return null;
            return (await response.Content.ReadFromJsonAsync<ExternalGroup>())?.GroupName;
        }
        catch (Fault) { return null; }
    }

    async Task<HttpResponseMessage> Send(HttpMethod method, string path, string? token, HttpContent? body = null)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var request = new HttpRequestMessage(method, new Uri(Root, path)) { Content = body };
            if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return await http.SendAsync(request, timeout.Token);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            throw Unavailable();
        }
    }

    static Fault Unavailable() => new(503, "API студентов недоступен. Повторите попытку позже.");
}
