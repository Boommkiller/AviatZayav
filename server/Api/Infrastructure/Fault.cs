namespace AviatZayav.Api.Infrastructure;

/// <summary>Ожидаемая ошибка с HTTP-кодом и текстом для пользователя.</summary>
public class Fault(int status, string message) : Exception(message)
{
    public int Status => status;
}
