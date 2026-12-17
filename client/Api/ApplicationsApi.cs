namespace Permaviat.Api;

/// <summary>Заявления: черновик, вложения, отправка, карточка и решение сотрудника.</summary>
public class ApplicationsApi(ApiClient api)
{
    public Task<List<Case>> List(int page = 1) => api.Get<List<Case>>($"applications?page={page}");

    public Task<Details> Get(int id) => api.Get<Details>($"applications/{id}");

    /// <summary>Создаёт черновик или сохраняет изменения существующего.</summary>
    public Task<Change> SaveDraft(int serviceId, string reason, Change? draft) => draft == null
        ? api.Post<Change>("applications", new { serviceId, reason })
        : api.Patch<Change>($"applications/{draft.Id}", new { serviceId, reason, draft.Version });

    public async Task<Change> Upload(Change draft, string file)
    {
        using var form = await ApiClient.FileForm(file);
        return await api.Post<Change>($"applications/{draft.Id}/documents?version={draft.Version}", form);
    }

    public Task<Change> Submit(Change draft) => api.Post<Change>($"applications/{draft.Id}/submit", new { draft.Version });

    /// <summary>Бланк заявления (.docx), заполненный данными студента.</summary>
    public Task<byte[]> Blank(int id) => api.Get<byte[]>($"applications/{id}/blank");

    public Task<byte[]> Document(int fileId) => api.Get<byte[]>($"documents/{fileId}");

    public Task<object> Decide(int id, int version, string state, string comment, decimal amount, DateOnly start, DateOnly end) =>
        api.Post<object>($"applications/{id}/decision", new { state, version, amount, start, end, comment });
}
