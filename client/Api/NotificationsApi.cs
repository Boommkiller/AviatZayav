namespace Permaviat.Api;

/// <summary>Уведомления студента и сводка главной страницы.</summary>
public class NotificationsApi(ApiClient api)
{
    public Task<List<Notice>> List() => api.Get<List<Notice>>("notifications");

    public Task<object> MarkRead(int id) => api.Patch<object>($"notifications/{id}/read", new { });

    public Task<Dashboard> Dashboard() => api.Get<Dashboard>("dashboard");
}
