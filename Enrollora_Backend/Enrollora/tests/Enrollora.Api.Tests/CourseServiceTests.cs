using Enrollora.Api.Data;
using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Enrollora.Api.Tests;

public sealed class CourseServiceTests
{
    [Fact]
    public async Task CreateAsync_TrimsCourseTextAndReturnsCourseDetails()
    {
        using var context = CreateContext();
        var service = CreateService(context);
        var request = new SaveCourseRequest
        {
            CourseName = "  Backend Testing  ",
            Duration = "  8 weeks  ",
            Fees = 100,
            Capacity = 20,
            IsActive = true
        };

        var result = await service.CreateAsync(request, CancellationToken.None);

        Assert.True(result.CourseId > 0);
        Assert.Equal("Backend Testing", result.CourseName);
        Assert.Equal("8 weeks", result.Duration);
        Assert.Equal(100, result.Fees);
        Assert.Equal(20, result.Capacity);
        Assert.Equal(0, result.EnrolledCount);
        Assert.Equal(20, result.AvailableSeats);
        Assert.True(result.IsActive);

        var savedCourse = await context.Courses.SingleAsync();
        Assert.Equal(result.CourseId, savedCourse.CourseId);
    }

    [Fact]
    public async Task GetByIdAsync_CountsOnlyActiveEnrollments()
    {
        using var context = CreateContext();
        var course = new Course
        {
            CourseName = "Backend Testing",
            Duration = "8 weeks",
            Fees = 100,
            Capacity = 5
        };
        context.Courses.Add(course);
        await context.SaveChangesAsync();
        context.Enrollments.AddRange(
            new Enrollment { CourseId = course.CourseId, StudentId = 1, Status = EnrollmentStatus.Active },
            new Enrollment { CourseId = course.CourseId, StudentId = 2, Status = EnrollmentStatus.Active },
            new Enrollment { CourseId = course.CourseId, StudentId = 3, Status = EnrollmentStatus.Cancelled });
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var result = await service.GetByIdAsync(course.CourseId, CancellationToken.None);

        Assert.Equal(2, result.EnrolledCount);
        Assert.Equal(3, result.AvailableSeats);
        Assert.Equal(course.CourseName, result.CourseName);
    }

    [Fact]
    public async Task UpdateAsync_RejectsCapacityBelowActiveEnrollmentCount()
    {
        using var context = CreateContext();
        var course = new Course
        {
            CourseName = "Original Course",
            Duration = "4 weeks",
            Fees = 50,
            Capacity = 5
        };
        context.Courses.Add(course);
        await context.SaveChangesAsync();
        context.Enrollments.AddRange(
            new Enrollment { CourseId = course.CourseId, StudentId = 1, Status = EnrollmentStatus.Active },
            new Enrollment { CourseId = course.CourseId, StudentId = 2, Status = EnrollmentStatus.Active });
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var request = new SaveCourseRequest
        {
            CourseName = "Changed Course",
            Duration = "6 weeks",
            Fees = 75,
            Capacity = 1
        };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.UpdateAsync(course.CourseId, request, CancellationToken.None));

        Assert.Equal("Capacity cannot be lower than current active enrollments.", exception.Message);
        Assert.Equal("Original Course", course.CourseName);
        Assert.Equal(5, course.Capacity);
    }

    [Fact]
    public async Task DeactivateAsync_MarksCourseInactive()
    {
        using var context = CreateContext();
        var course = new Course
        {
            CourseName = "Backend Testing",
            Duration = "8 weeks",
            Fees = 100,
            Capacity = 20
        };
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        await service.DeactivateAsync(course.CourseId, CancellationToken.None);

        var savedCourse = await context.Courses.SingleAsync();
        Assert.False(savedCourse.IsActive);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static CourseService CreateService(ApplicationDbContext context) =>
        new(new Repository<Course>(context), new Repository<Enrollment>(context));
}
