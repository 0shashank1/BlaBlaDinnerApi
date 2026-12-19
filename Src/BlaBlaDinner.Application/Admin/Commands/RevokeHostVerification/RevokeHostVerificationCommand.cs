using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.RevokeHostVerification;

public record RevokeHostVerificationCommand(
    Guid ActorUserId,
    Guid HostId,
    string? Reason) : IRequest<ErrorOr<HostProfile>>;
