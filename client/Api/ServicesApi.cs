namespace Permaviat.Api;

/// <summary>Справочник услуг: стипендии и материальная помощь.</summary>
public class ServicesApi(ApiClient api)
{
    public Task<List<Service>> List() => api.Get<List<Service>>("services");

    public Task<Service> Requirements(int id) => api.Get<Service>($"services/{id}/requirements");
}
