using GhaylShield.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Catalog.Contracts.v1.Categories;

public sealed record GetCategoryTreeQuery : IQuery<IReadOnlyList<CategoryTreeNodeDto>>;
