using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;

namespace Bolao.Api.Comum;

/// <summary>Declara o JWT no documento OpenAPI, para a tela de documentação (Scalar) aceitar o token.</summary>
internal sealed class EsquemaBearerNoOpenApi : IOpenApiDocumentTransformer
{
    public const string Nome = "Bearer";

    public Task TransformAsync(OpenApiDocument documento, OpenApiDocumentTransformerContext contexto, CancellationToken ct)
    {
        documento.Info.Title = "Bolão Mega API";
        documento.Components ??= new OpenApiComponents();
        documento.Components.SecuritySchemes[Nome] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Token devolvido por POST /auth/login.",
        };
        documento.SecurityRequirements.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = Nome } }] = [],
        });
        return Task.CompletedTask;
    }
}
