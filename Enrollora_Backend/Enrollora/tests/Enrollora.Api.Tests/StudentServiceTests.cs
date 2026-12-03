using Enrollora.Api.Data;
using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Enrollora.Api.Tests;

public sealed class StudentServiceTests
{
    [Fact]
    public async Task GetStudentsAsync_FiltersAndPaginatesResults()
    {
        await using var context = CreateContext();
        context.Students.AddRange(
            CreateStudent(1, "Asha", "Computer Science", StudentStatus.Approved, 20),
            CreateStudent(2, "Bala", "Computer Science", StudentStatus.Pending, 22),
            CreateStudent(3, "Chitra", "Mathematics", StudentStatus.Approved, 21));
        await context.SaveChangesAsync();
        var service = CreateService(context);
        var query = new StudentQuery
        {
            Department = "Computer Science",
            Status = StudentStatus.Approved,
            PageNumber = 1,
            PageSize = 1
        };

        var result = await service.GetStudentsAsync(query, CancellationToken.None);

        var student = Assert.Single(result.Items);
        Assert.Equal("Asha", student.Name);
        Assert.Equal(1, result.TotalRecords);
        Assert.Equal(1, result.TotalPages);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(1, result.PageSize);
    }

    [Fact]
    public async Task UpdateMeAsync_TrimsEditableFieldsAndPreservesAccountDetails()
    {
        await using var context = CreateContext();
        var student = CreateStudent(7, "Old Name", "Old Department", StudentStatus.Approved, 20);
        student.Email = "asha@example.com";
        context.Students.Add(student);
        await context.SaveChangesAsync();
        var service = CreateService(context);
        var request = new UpdateStudentRequest
        {
            Name = "  Asha Rao  ",
            Department = "  Computer Science  ",
            Age = 21,
            CGPA = 8.5m
        };

        var result = await service.UpdateMeAsync(student.StudentId, request, CancellationToken.None);

        Assert.Equal("Asha Rao", result.Name);
        Assert.Equal("Computer Science", result.Department);
        Assert.Equal(21, result.Age);
        Assert.Equal(8.5m, result.CGPA);
        Assert.Equal("asha@example.com", result.Email);
        Assert.Equal(StudentStatus.Approved, result.Status);

        var savedStudent = await context.Students.SingleAsync();
        Assert.Equal("Asha Rao", savedStudent.Name);
        Assert.Equal("asha@example.com", savedStudent.Email);
    }

    [Fact]
    public async Task ReviewAsync_ApprovesPendingStudent()
    {
        await using var context = CreateContext();
        var student = CreateStudent(1, "Asha", "Computer Science", StudentStatus.Pending, 20);
        context.Students.Add(student);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        await service.ReviewAsync(student.StudentId, StudentStatus.Approved, CancellationToken.None);

        var savedStudent = await context.Students.SingleAsync();
        Assert.Equal(StudentStatus.Approved, savedStudent.Status);
        Assert.NotNull(savedStudent.ReviewedAt);
    }

    [Fact]
    public async Task ReviewAsync_RejectsAlreadyReviewedStudent()
    {
        await using var context = CreateContext();
        var student = CreateStudent(1, "Asha", "Computer Science", StudentStatus.Approved, 20);
        context.Students.Add(student);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ReviewAsync(student.StudentId, StudentStatus.Rejected, CancellationToken.None));

        Assert.Equal("Only pending registrations can be reviewed.", exception.Message);
        Assert.Equal(StudentStatus.Approved, student.Status);
    }

    [Fact]
    public async Task ReviewAsync_RejectsPendingAsReviewOutcome()
    {
        await using var context = CreateContext();
        var service = CreateService(context);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.ReviewAsync(1, StudentStatus.Pending, CancellationToken.None));

        Assert.Equal("Review status must be Approved or Rejected.", exception.Message);
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsWhenStudentDoesNotExist()
    {
        await using var context = CreateContext();
        var service = CreateService(context);

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.GetByIdAsync(404, CancellationToken.None));

        Assert.Equal("Student was not found.", exception.Message);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static StudentService CreateService(ApplicationDbContext context) =>
        new(new Repository<Student>(context));

    private static Student CreateStudent(
        int id, string name, string department, StudentStatus status, int age) =>
        new()
        {
            StudentId = id,
            Name = name,
            Email = $"student{id}@example.com",
            PasswordHash = "hash",
            Department = department,
            Age = age,
            CGPA = 8.0m,
            Status = status,
            RegisteredAt = new DateTime(2026, 1, id, 0, 0, 0, DateTimeKind.Utc)
        };
}
