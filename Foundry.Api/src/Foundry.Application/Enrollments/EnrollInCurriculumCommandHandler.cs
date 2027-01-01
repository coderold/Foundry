using Foundry.Application.Common;
using Foundry.Domain.Entities;
using Foundry.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Foundry.Application.Enrollments;

public sealed class EnrollInCurriculumCommandHandler(IAppDbContext db)
    : IRequestHandler<EnrollInCurriculumCommand, Guid>
{
    public async Task<Guid> Handle(EnrollInCurriculumCommand request, CancellationToken cancellationToken)
    {
        var curriculum = await db.Curricula
            .FirstOrDefaultAsync(c => c.Id == request.CurriculumId && c.IsPublished, cancellationToken)
            ?? throw new InvalidOperationException($"Curriculum {request.CurriculumId} not found or not published.");

        bool alreadyEnrolled = await db.Enrollments
            .AnyAsync(e => e.UserId == request.UserId && e.CurriculumId == request.CurriculumId, cancellationToken);

        var enrollment = Enrollment.Create(request.UserId, request.CurriculumId, alreadyEnrolled);

        db.Enrollments.Add(enrollment);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Data["SqlState"] as string == "23505"
            || ex.InnerException?.Message.Contains("23505", StringComparison.Ordinal) == true)
        {
            throw new DuplicateEnrollmentException(request.UserId, request.CurriculumId);
        }

        return enrollment.Id;
    }
}
