using GhaylShield.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylShield.Modules.Identity.Contracts.v1.Impersonation.EndImpersonation;

public sealed record EndImpersonationCommand() : ICommand<TokenResponse>;
