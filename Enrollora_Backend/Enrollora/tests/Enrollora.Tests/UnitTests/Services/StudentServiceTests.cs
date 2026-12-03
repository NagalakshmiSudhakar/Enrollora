using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Moq;
using Xunit;
using Enrollora.Tests.Helpers;

namespace Enrollora.Tests.UnitTests.Services;

public class StudentServiceTests
{
    [Fact]
    public async Task ReviewAsync_WithPendingStatus_ShouldThrowArgumentException()
    {
        // Arrange
        var repository = new Mock<IRepository<Student>>();
        var service = new StudentService(repository.Object);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ReviewAsync(
                1,
                StudentStatus.Pending,
                CancellationToken.None));

        // Verify
        repository.Verify(
            x => x.Query(It.IsAny<bool>()),
            Times.Never);

        repository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // UT02 – Review non-existing student

    [Fact]
    public async Task ReviewAsync_WithNonExistingStudent_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        await using var database = new TestDatabase();
        await database.InitializeAsync();

        var repository = new Mock<IRepository<Student>>();

        repository
            .Setup(x => x.Query(It.IsAny<bool>()))
            .Returns(database.Context.Students);

        var service = new StudentService(repository.Object);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.ReviewAsync(
                1,
                StudentStatus.Approved,
                CancellationToken.None));

        // Verify
        repository.Verify(
            x => x.Update(It.IsAny<Student>()),
            Times.Never);

        repository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // Our next test, UT03 – Approve a pending student successfully
    [Fact]
    public async Task ReviewAsync_WithPendingStudent_ShouldApproveStudent()
    {
        // Arrange
        await using var database = new TestDatabase();
        await database.InitializeAsync();

        var student = new Student
        {
            Name = "Test Student",
            Email = "test@example.com",
            PasswordHash = "hashed-password",
            Department = "CSE",
            Age = 21,
            CGPA = 8.5m,
            Status = StudentStatus.Pending,
            RegisteredAt = DateTime.UtcNow
        };

        database.Context.Students.Add(student);
        await database.Context.SaveChangesAsync();

        var repository = new Mock<IRepository<Student>>();

        // Return EF Core DbSet, not an ordinary IQueryable
        repository
            .Setup(x => x.Query(It.IsAny<bool>()))
            .Returns(() => database.Context.Students);

        repository
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(ct =>
                database.Context.SaveChangesAsync(ct));

        var service = new StudentService(repository.Object);

        // Act
        await service.ReviewAsync(
            student.StudentId,
            StudentStatus.Approved,
            CancellationToken.None);

        // Assert
        Assert.Equal(StudentStatus.Approved, student.Status);
        Assert.NotNull(student.ReviewedAt);

        repository.Verify(
            x => x.Update(It.Is<Student>(s =>
                s.Status == StudentStatus.Approved)),
            Times.Once);

        repository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
   
    }
}
