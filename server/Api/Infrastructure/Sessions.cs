using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace AviatZayav.Api.Infrastructure;

/// <summary>
/// Сессии в памяти процесса: случайный токен → пользователь на два часа.
/// Для студента хранится токен внешней системы, чтобы перепроверять его статус.
/// </summary>
public class Sessions
{
    record Entry(int Id, DateTime Until, string? ExternalToken);

    readonly ConcurrentDictionary<string, Entry> active = new();

    public string Issue(int id, string? externalToken = null)
    {
        foreach (var item in active)
            if (item.Value.Until <= DateTime.UtcNow)
                active.TryRemove(item.Key, out _);

        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        active[key] = new(id, DateTime.UtcNow.AddHours(2), externalToken);
        return key;
    }

    public int Read(string key) =>
        active.TryGetValue(key, out var s) && s.Until > DateTime.UtcNow ? s.Id : 0;

    public string? ExternalToken(string key) =>
        active.TryGetValue(key, out var s) && s.Until > DateTime.UtcNow ? s.ExternalToken : null;

    public void End(string key) => active.TryRemove(key, out _);
}
