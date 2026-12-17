using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace AviatZayav.Api.Infrastructure;

/// <summary>Порядок групп в Swagger UI: от входа до выплат.</summary>
public class SwaggerTagOrder : IDocumentFilter
{
    static readonly string[] Order = { "Вход и профиль", "Заявления", "Документы и бланки", "Уведомления и главная", "Выплаты" };

    public void Apply(OpenApiDocument doc, DocumentFilterContext context)
    {
        if (doc.Tags == null) return;
        int Rank(OpenApiTag t) => Array.IndexOf(Order, t.Name) is var i and >= 0 ? i : Order.Length;
        doc.Tags = doc.Tags.OrderBy(Rank).ToList();
    }
}
