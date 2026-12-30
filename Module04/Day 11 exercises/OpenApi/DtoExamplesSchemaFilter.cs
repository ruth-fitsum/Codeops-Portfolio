using AddisEats.Api.DTOs;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace AddisEats.Api.OpenApi;

/// <summary>Adds a realistic Addis Ababa example to every property exposed by a DTO schema.</summary>
public sealed class DtoExamplesSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        foreach (var property in schema.Properties)
        {
            var example = GetExample(context.Type, property.Key);
            if (example is not null)
            {
                property.Value.Example = example;
            }
        }

        if (context.Type == typeof(CreateOrderRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["customerName"] = new OpenApiString("Example Customer"),
                ["customerMobile"] = new OpenApiString("0911000000"),
                ["restaurantId"] = new OpenApiInteger(1),
                ["deliveryArea"] = new OpenApiString("Bole"),
                ["items"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["menuItemId"] = new OpenApiInteger(11),
                        ["quantity"] = new OpenApiInteger(2)
                    }
                },
                ["deliveryInstructions"] = new OpenApiString("Please leave the order at reception.")
            };
        }
    }

    private static IOpenApiAny? GetExample(Type schemaType, string property) => property switch
    {
        "menuItemId" => new OpenApiInteger(11),
        "id" or "restaurantId" => new OpenApiInteger(1),
        "customerName" => new OpenApiString("Example Customer"),
        "customerMobile" => new OpenApiString("0911000000"),
        "name" when schemaType == typeof(MenuItemDto) => new OpenApiString("Shiro"),
        "name" => new OpenApiString("Bole Sunrise Kitchen"),
        "deliveryArea" => new OpenApiString("Bole"),
        "deliveryFee" => new OpenApiDouble(45.00),
        "price" => new OpenApiDouble(250.00),
        "totalEtb" => new OpenApiDouble(545.00),
        "status" when schemaType == typeof(ApiProblemDetails) => new OpenApiInteger(404),
        "status" when schemaType == typeof(UpdateOrderStatusRequest) => new OpenApiString("Preparing"),
        "status" => new OpenApiString("Confirmed"),
        "deliveryInstructions" => new OpenApiString("Please leave the order at reception."),
        "category" => new OpenApiString("Main"),
        "page" => new OpenApiInteger(1),
        "limit" when schemaType == typeof(MenuQuery) => new OpenApiInteger(20),
        "limit" => new OpenApiInteger(5),
        "totalCount" => new OpenApiInteger(12),
        "totalPages" => new OpenApiInteger(3),
        "quantity" => new OpenApiInteger(2),
        "message" when schemaType == typeof(Error) => new OpenApiString("The requested order was not found."),
        "message" => new OpenApiString("Admin dashboard reached."),
        "value" => new OpenApiString("Example successful result"),
        "error" => new OpenApiObject
        {
            ["code"] = new OpenApiString("ORDER_NOT_FOUND"),
            ["message"] = new OpenApiString("The requested order was not found.")
        },
        "code" => new OpenApiString("ORDER_NOT_FOUND"),
        "traceId" => new OpenApiString("day10-mini-project-001"),
        "type" => new OpenApiString("about:blank"),
        "title" => new OpenApiString("Order not found"),
        "detail" => new OpenApiString("No order exists with the supplied identifier."),
        "instance" => new OpenApiString("/api/v1/orders/999"),
        "errors" => new OpenApiObject
        {
            ["customerMobile"] = new OpenApiArray { new OpenApiString("Enter a valid Ethiopian mobile number.") }
        },
        "items" => ExampleItems(schemaType),
        "area" => new OpenApiString("Bole"),
        "areas" => new OpenApiArray { new OpenApiString("Bole"), new OpenApiString("Kazanchis") },
        _ => null
    };

    private static IOpenApiAny ExampleItems(Type schemaType)
    {
        if (schemaType == typeof(CreateOrderRequest) || schemaType == typeof(OrderLineRequest))
        {
            return new OpenApiArray
            {
                new OpenApiObject
                {
                    ["menuItemId"] = new OpenApiInteger(11),
                    ["quantity"] = new OpenApiInteger(2)
                }
            };
        }

        if (schemaType.IsGenericType && schemaType.GetGenericTypeDefinition() == typeof(CollectionResponse<>))
        {
            var itemType = schemaType.GetGenericArguments()[0];
            if (itemType == typeof(RestaurantDto))
            {
                return new OpenApiArray { new OpenApiObject
                {
                    ["id"] = new OpenApiInteger(1),
                    ["name"] = new OpenApiString("Bole Sunrise Kitchen"),
                    ["area"] = new OpenApiString("Bole"),
                    ["deliveryFee"] = new OpenApiDouble(45.00)
                }};
            }
            if (itemType == typeof(MenuItemDto))
            {
                return new OpenApiArray { new OpenApiObject
                {
                    ["id"] = new OpenApiInteger(11),
                    ["name"] = new OpenApiString("Shiro"),
                    ["category"] = new OpenApiString("Main"),
                    ["price"] = new OpenApiDouble(250.00)
                }};
            }
        }
        return new OpenApiArray();
    }
}
