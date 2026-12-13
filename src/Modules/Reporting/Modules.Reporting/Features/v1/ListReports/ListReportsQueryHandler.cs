using GhaylShield.Modules.Reporting.Contracts;
using GhaylShield.Modules.Reporting.Contracts.v1;
using Mediator;

namespace GhaylShield.Modules.Reporting.Features.v1.ListReports;

public sealed class ListReportsQueryHandler(ReportService service) : IQueryHandler<ListReportsQuery, List<ReportDefinition>>
{
    public async ValueTask<List<ReportDefinition>> Handle(ListReportsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await service.ListAsync(cancellationToken).ConfigureAwait(false);
    }
}