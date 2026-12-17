namespace AviatZayav.Api.Services;

/// <summary>
/// Демо-режим электронной приёмной (StudentsApi:Mode=Demo): несколько вымышленных учётных записей
/// для показа без внешней системы. Пароль у всех — DemoPassword (по умолчанию Demo-2026!).
/// </summary>
public static class DemoStudents
{
    public record Account(string Email, string Name, int ApplicantId, string? Group, bool IsStudent);

    public static readonly Account[] Accounts =
    {
        new("student@demo.local", "Иванов Иван Иванович", 104, "ИСП-21-1", true),
        new("petrova@demo.local", "Петрова Анна Игоревна", 105, "ИСП-22-2", true),
        new("applicant@demo.local", "Орлов Никита Олегович", 106, null, false)
    };

    const string TokenPrefix = "demo-";

    static ExternalUser Summary(Account a, int index) => new(index + 1, a.Email, a.Name, a.ApplicantId, a.IsStudent);

    public static ExternalLogin? Login(string email, string password, string demoPassword)
    {
        var index = Array.FindIndex(Accounts, a => a.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        if (index < 0 || password != demoPassword) return null;
        return new(TokenPrefix + Accounts[index].ApplicantId, DateTime.UtcNow.AddDays(1), Summary(Accounts[index], index));
    }

    public static ExternalUser? Me(string token)
    {
        var index = Array.FindIndex(Accounts, a => TokenPrefix + a.ApplicantId == token);
        return index < 0 ? null : Summary(Accounts[index], index);
    }

    public static string? GroupName(int applicantId) => Accounts.FirstOrDefault(a => a.ApplicantId == applicantId)?.Group;
}
