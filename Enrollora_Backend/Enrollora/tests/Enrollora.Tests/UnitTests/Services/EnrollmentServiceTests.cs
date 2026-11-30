
using Enrollora.Api.Data;
using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Enrollora.Tests.Helpers;
using Moq;
using Xunit;

namespace Enrollora.Tests.UnitTests.Services;

public class EnrollmentServiceTests
{
    [Fact(Skip = "Pending database provider compatibility setup")]
    public async Task CreateAsync_WithPendingStudent_ShouldThrowInvalidOperationException()
    {
        // Arrange
        await using var database = new TestDatabase();
        await database.InitializeAsync();

        var student = new Student
        {
            StudentId = 1,
            Name = "Arun",
            Email = "arun@test.com",
            PasswordHash = "test-hash",
            Department = "CSE",
            Age = 21,
            CGPA = 8.5m,
            Status = StudentStatus.Pending
        };

        await database.Context.Students.AddAsync(student);
        await database.Context.SaveChangesAsync();

        var studentRepository = new Mock<IRepository<Student>>();
        var courseRepository = new Mock<IRepository<Course>>();
        var enrollmentRepository = new Mock<IRepository<Enrollment>>();

        studentRepository
            .Setup(x => x.Query(It.IsAny<bool>()))
            .Returns(database.Context.Students);

        courseRepository
            .Setup(x => x.Query(It.IsAny<bool>()))
            .Returns(database.Context.Courses);

        enrollmentRepository
            .Setup(x => x.Query(It.IsAny<bool>()))
            .Returns(database.Context.Enrollments);

        var service = new EnrollmentService(
            database.Context,
            enrollmentRepository.Object,
            studentRepository.Object,
            courseRepository.Object);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(
                1,
                1,
                CancellationToken.None));
    }
}
