using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using pharmacy_warehouse_platform;

namespace pharmacy_warehouse_platform.Swagger;

public sealed class AuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType?.Name == "AuthController" &&
            (context.MethodInfo.Name is "Login" or "Refresh") &&
            operation.Responses.TryGetValue("403", out var authAccessResponse))
        {
            authAccessResponse.Description = "Rejected and inactive accounts are denied; pending accounts can log in and refresh their access token.";
        }

        var actionAttributes = context.MethodInfo.GetCustomAttributes(inherit: true);
        var controllerAttributes = context.MethodInfo.DeclaringType?.GetCustomAttributes(inherit: true)
            ?? Array.Empty<object>();
        var attributes = actionAttributes.Concat(controllerAttributes).ToArray();

        if (attributes.OfType<AllowAnonymousAttribute>().Any() ||
            !attributes.OfType<AuthorizeAttribute>().Any())
        {
            return;
        }

        const string forbiddenDescription = "Forbidden. Pending accounts must be approved to access this endpoint; rejected and inactive accounts are denied. Pending accounts can access their account details and notifications.";
        if (!operation.Responses.TryGetValue("403", out var forbiddenResponse))
        {
            operation.Responses["403"] = new OpenApiResponse
            {
                Description = forbiddenDescription,
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/json"] = new()
                    {
                        Schema = context.SchemaGenerator.GenerateSchema(typeof(ApiResponse), context.SchemaRepository)
                    }
                }
            };
        }
        else
        {
            forbiddenResponse.Description = forbiddenDescription;
        }

        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            }] = Array.Empty<string>()
        });
    }
}
