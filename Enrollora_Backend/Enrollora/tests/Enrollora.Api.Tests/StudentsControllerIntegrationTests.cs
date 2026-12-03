using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Enrollora.Api.Data;
using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Enrollora.Api.Tests;

public sealed class StudentsControllerIntegrationTests
{
    [Fact]
    public async Task GetMe_RequiresAuthentication_AndReturnsAuthenticatedStudentsProfile()
    {
        using var factory = new StudentApiFactory();
        await factory.SeedAsync(CreateStudent(7, "Asha Rao", StudentStatus.Approved));
        using var client = factory.CreateClient();

        var anonymousResponse = await client.GetAsync("/api/students/me");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "Student");
        client.DefaultRequestHeaders.Add(TestAuthHandler.StudentIdHeader, "7");
        var response = await client.GetAsync("/api/students/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var student = await response.Content.ReadFromJsonAsync<StudentResponse>();
        Assert.NotNull(student);
        Assert.Equal(7, student.StudentId);
        Assert.Equal("Asha Rao", student.Name);
        Assert.Equal("student7@example.com", student.Email);
        Assert.Equal(StudentStatus.Approved, student.Status);
    }

    [Fact]
    public async Task GetAll_RejectsStudentRole()
    {
        using var factory = new StudentApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "Student");
        client.DefaultRequestHeaders.Add(TestAuthHandler.StudentIdHeader, "7");

        var response = await client.GetAsync("/api/students");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Approve_AllowsAdministrator_AndPersistsStudentReview()
    {
        using var factory = new StudentApiFactory();
        await factory.SeedAsync(CreateStudent(12, "Bala Kumar", StudentStatus.Pending));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "Administrator");
        client.DefaultRequestHeaders.Add(TestAuthHandler.StudentIdHeader, "999");

        var response = await client.PutAsync("/api/students/12/approve", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var message = await response.Content.ReadFromJsonAsync<ApiMessage>();
        Assert.Equal("Student approved.", message?.Message);

        var savedStudent = await factory.FindStudentAsync(12);
        Assert.Equal(StudentStatus.Approved, savedStudent.Status);
        Assert.NotNull(savedStudent.ReviewedAt);
    }

    [Fact]
    public async Task UpdateMe_RejectsInvalidModel_AndLeavesProfileUnchanged()
    {
        using var factory = new StudentApiFactory();
        await factory.SeedAsync(CreateStudent(7, "Asha Rao", StudentStatus.Approved));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "Student");
        client.DefaultRequestHeaders.Add(TestAuthHandler.StudentIdHeader, "7");

        var response = await client.PutAsJsonAsync("/api/students/me", new
        {
            name = "",
            department = "Computer Science",
            age = 21,
            cgpa = 8.5
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var savedStudent = await factory.FindStudentAsync(7);
        Assert.Equal("Asha Rao", savedStudent.Name);
        Assert.Equal("Engineering", savedStudent.Department);
    }

    private static Student CreateStudent(int id, string name, StudentStatus status) =>
        new()
        {
            StudentId = id,
            Name = name,
            Email = $"student{id}@example.com",
            PasswordHash = "test-hash",
            Department = "Engineering",
            Age = 21,
            CGPA = 8.2m,
            Status = status,
            RegisteredAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
}

public sealed class StudentApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"students-integration-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.Scheme;
                    options.DefaultChallengeScheme = TestAuthHandler.Scheme;
                    options.DefaultScheme = TestAuthHandler.Scheme;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                    TestAuthHandler.Scheme, _ => { });
        });
    }

    public async Task SeedAsync(params Student[] students)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Students.AddRange(students);
        await db.SaveChangesAsync();
    }

    public async Task<Student> FindStudentAsync(int studentId)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Students.SingleAsync(student => student.StudentId == studentId);
    }
}

public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Scheme = "IntegrationTest";
    public const string RoleHeader = "X-Test-Role";
    public const string StudentIdHeader = "X-Test-Student-Id";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(RoleHeader, out var role) ||
            !Request.Headers.TryGetValue(StudentIdHeader, out var studentId))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, studentId.ToString()),
            new Claim(ClaimTypes.Name, "Integration Test User"),
            new Claim(ClaimTypes.Role, role.ToString())
        };
        var identity = new ClaimsIdentity(claims, Scheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
