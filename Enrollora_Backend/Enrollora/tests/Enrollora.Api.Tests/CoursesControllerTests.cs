using Enrollora.Api.Controllers;
using Enrollora.Api.DTOs;
using Enrollora.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Enrollora.Api.Tests;

public class CoursesControllerTests
{
    [Fact]
    public async Task Create_ReturnsCreatedResultWithCourseId()
    {
        var service = new Mock<ICourseService>();
        var request = new SaveCourseRequest
        {
            CourseName = "Backend Testing",
            Duration = "8 weeks",
            Fees = 100,
            Capacity = 20
        };
        var expected = new CourseResponse(
            42, "Backend Testing", "8 weeks", 100, 20, 0, 20, true);

        service
            .Setup(s => s.CreateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = new CoursesController(service.Object);

        var result = await controller.Create(request, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(nameof(CoursesController.GetById), created.ActionName);
        Assert.Equal(42, created.RouteValues!["id"]);
        Assert.Same(expected, created.Value);

        service.Verify(
            s => s.CreateAsync(request, It.IsAny<CancellationToken>()),
            Times.Once);
    }


    [Fact]
    public async Task Create_ThrowsException_WhenServiceFails()
    {
        // Arrange
        var service = new Mock<ICourseService>();

        var request = new SaveCourseRequest
        {
            CourseName = "Backend Testing",
            Duration = "8 weeks",
            Fees = 100,
            Capacity = 20
        };

        service
            .Setup(s => s.CreateAsync(
                request,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        var controller = new CoursesController(service.Object);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<Exception>(
            () => controller.Create(request, CancellationToken.None));

        Assert.Equal("Database error", exception.Message);

        service.Verify(
            s => s.CreateAsync(request, It.IsAny<CancellationToken>()),
            Times.Once);
    }

}