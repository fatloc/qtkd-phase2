using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace QTKD.Api.Auth;

public sealed class SalesOpenApiTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SalesTokenHandler.SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            Description = "Enter the local Qtkd:SalesToken value."
        };

        foreach (var description in context.DescriptionGroups.SelectMany(group => group.Items))
        {
            if (!description.ActionDescriptor.EndpointMetadata.OfType<AuthorizeAttribute>().Any() ||
                description.RelativePath is null ||
                description.HttpMethod is null)
            {
                continue;
            }

            if (document.Paths.TryGetValue("/" + description.RelativePath, out var path) &&
                path.Operations is not null && path.Operations.TryGetValue(new HttpMethod(description.HttpMethod), out var operation))
            {
                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(SalesTokenHandler.SchemeName, document)] = []
                });
            }
        }

        return Task.CompletedTask;
    }
}
