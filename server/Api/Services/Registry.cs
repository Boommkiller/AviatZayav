using System.Net;

namespace AviatZayav.Api.Services;

public record Verification(bool? Flag, string Message);

public record StatusReply(string ApplicantId, bool? IsStudent);

/// <summary>Сверка статуса студента во внешнем реестре (режимы Demo и Live).</summary>
public class Registry(HttpClient http, IConfiguration cfg)
{
    public string Mode => cfg["Registry:Mode"] ?? "Demo";

    public async Task<Verification> Lookup(string id)
    {
        if (Mode == "Demo") return Map(id, DemoStatus.Get(id));

        if (Mode != "Live" || !Uri.TryCreate(cfg["Registry:BaseUrl"], UriKind.Absolute, out var root) ||
            (root.Scheme != "https" && !(root.IsLoopback && root.Scheme == "http")))
            return new(null, "Проверьте адрес реестра.");

        for (int attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                using var timeout = new CancellationTokenSource(3000);
                using var req = new HttpRequestMessage(HttpMethod.Get,
                    new Uri(root, $"/api/v1/applicants/{Uri.EscapeDataString(id)}/student-status"));
                if (cfg["Registry:Key"] is string key) req.Headers.Authorization = new("Bearer", key);

                using var response = await http.SendAsync(req, timeout.Token);
                if ((int)response.StatusCode >= 500) continue;
                if (response.StatusCode == HttpStatusCode.NotFound) return Map(id, null);
                if (!response.IsSuccessStatusCode) return new(null, "Нет доступа к реестру. Обратитесь к сотруднику.");
                return Map(id, await response.Content.ReadFromJsonAsync<StatusReply>(timeout.Token));
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException) { continue; }
            catch (Exception e) when (e is not OutOfMemoryException) { return new(null, "Не удалось сверить ответ реестра."); }
        }
        return new(null, "Реестр недоступен. Данные сохранены, повторите действие позже.");
    }

    static Verification Map(string id, StatusReply? r) =>
        r?.ApplicantId != id || r.IsStudent == null
            ? new(null, "Запись не подтверждена. Уточните привязку у сотрудника.")
            : r.IsStudent.Value
                ? new(true, "Статус подтверждён")
                : new(false, "Статус студента не подтверждён. Обратитесь в учебную часть.");
}
