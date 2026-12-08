using Foundry.Domain.Entities;
using Foundry.Domain.Exceptions;

namespace Foundry.Domain.Tests;

public class EnrollmentTests
{
    [Fact]
    public void Create_HappyPath_ReturnsEnrollment()
    {
        var userId = Guid.NewGuid();
        var curriculumId = Guid.NewGuid();

        var enrollment = Enrollment.Create(userId, curriculumId, alreadyEnrolled: false);

        Assert.Equal(userId, enrollment.UserId);
        Assert.Equal(curriculumId, enrollment.CurriculumId);
        Assert.NotEqual(Guid.Empty, enrollment.Id);
    }

    [Fact]
    public void Create_AlreadyEnrolled_ThrowsDuplicateEnrollmentException()
    {
        var userId = Guid.NewGuid();
        var curriculumId = Guid.NewGuid();

        Assert.Throws<DuplicateEnrollmentException>(() =>
            Enrollment.Create(userId, curriculumId, alreadyEnrolled: true));
    }
}
