using GhaylShield.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Catalog.Contracts.v1.Products;

public sealed record GetProductByIdQuery(Guid ProductId) : IQuery<ProductDto>;
