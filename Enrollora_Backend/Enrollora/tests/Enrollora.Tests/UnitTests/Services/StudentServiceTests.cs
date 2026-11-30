using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Moq;
using Xunit;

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
}
