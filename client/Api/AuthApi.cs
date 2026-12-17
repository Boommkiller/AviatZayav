namespace Permaviat.Api;

/// <summary>Вход, выход и профиль текущего пользователя.</summary>
public class AuthApi(ApiClient api)
{
    public async Task<Session> Login(string login, string password)
    {
        var session = await api.Post<Session>("auth/login", new { login, password });
        api.Authorize(session.Token);
        return session;
    }

    public async Task Logout()
    {
        try { await api.Post<object>("auth/logout", new { }); }
        finally { api.Authorize(null); }
    }

    public Task<Profile> Profile() => api.Get<Profile>("me");
}
