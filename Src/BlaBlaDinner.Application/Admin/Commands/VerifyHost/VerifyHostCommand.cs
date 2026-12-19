using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.VerifyHost;

public record VerifyHostCommand(
    Guid ActorUserId,
    Guid HostId,
    string? Reason) : IRequest<ErrorOr<HostProfile>>;
