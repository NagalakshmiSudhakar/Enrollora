using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Moq;
using Xunit;
using System.ComponentModel.DataAnnotations;
using Enrollora.Api.DTOs;

namespace Enrollora.Tests.UnitTests.Services;

public class CourseServiceTests
{
    [Fact]
    public async Task CreateAsync_WithValidRequest_ShouldCreateCourse()
    {
        // Arrange
        var repository = new Mock<IRepository<Course>>();

        Course? capturedCourse = null;

        repository
            .Setup(x => x.AddAsync(
                It.IsAny<Course>(),
                It.IsAny<CancellationToken>()))
            .Callback<Course, CancellationToken>((course, ct) =>
            {
                capturedCourse = course;
            })
            .Returns(Task.CompletedTask);

        repository
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var service = new CourseService(
            repository.Object,
            Mock.Of<IRepository<Enrollment>>());

        var request = new SaveCourseRequest
        {
            CourseName = "  ASP.NET Core  ",
            Duration = "  45 Days  ",
            Fees = 15000,
            Capacity = 40,
            IsActive = true
        };

        // Act
        var result = await service.CreateAsync(
            request,
            CancellationToken.None);

        // Assert
        Assert.NotNull(capturedCourse);
        Assert.Equal("ASP.NET Core", capturedCourse.CourseName);
        Assert.Equal("45 Days", capturedCourse.Duration);
        Assert.Equal(15000, capturedCourse.Fees);
        Assert.Equal(40, capturedCourse.Capacity);
        Assert.True(capturedCourse.IsActive);

        Assert.Equal("ASP.NET Core", result.CourseName);
        Assert.Equal(0, result.EnrolledCount);
        Assert.Equal(40, result.AvailableSeats);

        // Verify
        repository.Verify(
            x => x.AddAsync(
                It.IsAny<Course>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        repository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // UT05 – Course request validation using [Theory]

    [Theory]
    [InlineData("", "3 Months", 10000, 30)]
    [InlineData("Valid Course", "", 10000, 30)]
    [InlineData("Valid Course", "3 Months", -100, 30)]
    [InlineData("Valid Course", "3 Months", 10000, 0)]
    [InlineData("Valid Course", "3 Months", 10000, 100001)]
    public void SaveCourseRequest_WithInvalidValues_ShouldFailValidation(
    string courseName,
    string duration,
    decimal fees,
    int capacity)
    {
        // Arrange
        var request = new SaveCourseRequest
        {
            CourseName = courseName,
            Duration = duration,
            Fees = fees,
            Capacity = capacity
        };

        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();

        // Act
        var isValid = Validator.TryValidateObject(
            request,
            context,
            results,
            validateAllProperties: true);

        // Assert
        Assert.False(isValid);
        Assert.NotEmpty(results);
    }
}