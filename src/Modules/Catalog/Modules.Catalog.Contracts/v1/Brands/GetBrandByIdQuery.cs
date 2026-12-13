using GhaylShield.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Catalog.Contracts.v1.Brands;

public sealed record GetBrandByIdQuery(Guid BrandId) : IQuery<BrandDto>;
