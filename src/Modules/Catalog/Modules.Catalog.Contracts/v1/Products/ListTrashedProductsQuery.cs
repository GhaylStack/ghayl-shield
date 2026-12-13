using GhaylShield.Framework.Shared.Persistence;
using GhaylShield.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Catalog.Contracts.v1.Products;

public sealed record ListTrashedProductsQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<ProductDto>>;
