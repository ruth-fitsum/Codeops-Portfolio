using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace AddisEats.Api.OpenApi;

/// <summary>Adds examples to query and path parameters that MVC expands from query DTO properties.</summary>
public sealed class DtoParameterExamplesFilter : IParameterFilter
{
    public void Apply(OpenApiParameter parameter, ParameterFilterContext context)
    {
        parameter.Example = parameter.Name switch
        {
            "id" => new OpenApiInteger(1),
            "area" => new OpenApiString("Bole"),
            "areas" => new OpenApiArray
            {
                new OpenApiString("Bole"),
                new OpenApiString("Kazanchis")
            },
            "page" => new OpenApiInteger(1),
            "limit" => new OpenApiInteger(5),
            "X-Api-Key" => new OpenApiString("replace-with-a-local-development-key"),
            _ => parameter.Example
        };
    }
}
