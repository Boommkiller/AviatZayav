namespace Permaviat.Api;

/// <summary>Назначения, начисления и реестр выплат.</summary>
public class FinanceApi(ApiClient api)
{
    public Task<List<Award>> Awards() => api.Get<List<Award>>("awards");

    public Task<object> Accrue(int awardId, DateOnly period) => api.Post<object>($"awards/{awardId}/payments", new { period });

    public Task<List<Payment>> Payments() => api.Get<List<Payment>>("payments");

    public Task<object> ConfirmPayment(int paymentId) => api.Post<object>($"payments/{paymentId}/confirm", new { });
}
