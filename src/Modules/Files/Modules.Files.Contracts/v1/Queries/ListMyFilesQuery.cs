using System.Collections.ObjectModel;
using GhaylShield.Modules.Files.Contracts.v1.DTOs;
using Mediator;

namespace GhaylShield.Modules.Files.Contracts.v1.Queries;

public sealed record ListMyFilesQuery(int Page = 1, int PageSize = 20) : IQuery<ReadOnlyCollection<FileAssetDto>>;
