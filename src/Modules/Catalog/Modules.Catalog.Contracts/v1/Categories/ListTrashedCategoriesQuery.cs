using GhaylShield.Framework.Shared.Persistence;
using GhaylShield.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Catalog.Contracts.v1.Categories;

public sealed record ListTrashedCategoriesQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<CategoryDto>>;
