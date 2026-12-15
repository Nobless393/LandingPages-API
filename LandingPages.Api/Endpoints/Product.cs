using Carter;
using LandingPages.Domain.Common.Result;
using LandingPages.Api.Extensions;
using LandingPages.Application.Feature.Products;
using LandingPages.Contracts.Product;
using LandingPages.Contracts.Common.Constants;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LandingPages.Api.Endpoints
{
    public class Product : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/v1/product")
               .WithTags(nameof(Product))
               .RequireAuthorization(Policies.StaffOrApiKey)
               .WithOpenApi();

            group.MapGet("/getproducts", GetProducts)
                .Produces<List<ProductVm>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest);

            group.MapGet("/{productId:int}", GetProductById)
                .Produces<ProductVm>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status404NotFound);

            group.MapPost("/", AddProduct)
                .RequireAuthorization(Policies.ContentEditors)
                .Produces<ProductVm>(StatusCodes.Status201Created)
                .ProducesValidationProblem()
                .ProducesProblem(StatusCodes.Status409Conflict);
        }

        public static async Task<IResult> AddProduct([FromBody] ProductRequest request, ISender sender)
            => (await sender.Send(new AddProductCommand(request)))
                .Match(product => Results.Created($"/api/v1/product/{product.Id}", product), ApiResults.Problem);

        public async Task<IResult> GetProducts(ISender sender)
        {
            var result = await sender.Send(new GetProductsQuery());
            return result.Match(
                response => Results.Ok(response),
                error => ApiResults.Problem(error));
        }

        public async Task<IResult> GetProductById(ISender sender, int productId)
        {
            var result = await sender.Send(new GetProductByIdQuery(productId));
            return result.Match(
                response => Results.Ok(response),
                error => ApiResults.Problem(error));
        }
    }
}
