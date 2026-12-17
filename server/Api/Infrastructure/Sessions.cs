using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace AviatZayav.Api.Infrastructure;

/// <summary>Сессии в памяти процесса: случайный токен → пользователь на два часа.</summary>
public class Sessions
{
    readonly ConcurrentDictionary<string, (int Id, DateTime Until)> active = new();

    public string Issue(int id)
    {
        foreach (var item in active)
            if (item.Value.Until <= DateTime.UtcNow)
                active.TryRemove(item.Key, out _);

        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        active[key] = (id, DateTime.UtcNow.AddHours(2));
        return key;
    }

    public int Read(string key) =>
        active.TryGetValue(key, out var s) && s.Until > DateTime.UtcNow ? s.Id : 0;

    public void End(string key) => active.TryRemove(key, out _);
}
