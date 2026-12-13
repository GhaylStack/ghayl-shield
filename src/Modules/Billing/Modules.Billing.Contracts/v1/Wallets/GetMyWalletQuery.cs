using GhaylShield.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylShield.Modules.Billing.Contracts.v1.Wallets;

public sealed record GetMyWalletQuery : IQuery<WalletDto>;
