using GhaylShield.Framework.Shared.Persistence;
using GhaylShield.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Billing.Contracts.v1.Invoices;

public sealed record GetMyInvoicesQuery(
    InvoiceStatus? Status = null,
    int? PeriodYear = null,
    int? PeriodMonth = null,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<PagedResponse<InvoiceDto>>;
