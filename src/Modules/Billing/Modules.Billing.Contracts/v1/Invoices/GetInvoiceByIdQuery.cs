using GhaylShield.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Billing.Contracts.v1.Invoices;

public sealed record GetInvoiceByIdQuery(Guid InvoiceId) : IQuery<InvoiceDto>;
