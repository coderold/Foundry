using MediatR;

namespace Foundry.Application.Enrollments;

/// <summary>Enroll the authenticated user in a published curriculum.</summary>
/// <param name="UserId">The authenticated user's ID.</param>
/// <param name="CurriculumId">The curriculum to enroll in.</param>
public record EnrollInCurriculumCommand(Guid UserId, Guid CurriculumId) : IRequest<Guid>;
