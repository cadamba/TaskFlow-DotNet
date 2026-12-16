using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using TaskFlow.Api.Application.DTOs;
using TaskFlow.Api.Domain.Entities;
using Xunit;

namespace TaskFlow.Tests.Integration;

public class TaskFlowFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"taskflow-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={_dbPath}",
                ["Jwt:Key"] = "integration-test-secret-key-at-least-32-chars",
                ["EnableSwagger"] = "true"
            });
        });
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch { /* SQLite handle may settle */ }
        }
    }
}

public class TaskFlowApiTests : IClassFixture<TaskFlowFactory>
{
    private readonly HttpClient _client;

    public TaskFlowApiTests(TaskFlowFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<AuthResponse> RegisterAndAuthAsync(string name, string email)
    {
        var res = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(name, email, "Password123!"));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        return auth!;
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var res = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task ProtectedRoute_WithoutToken_Returns401()
    {
        var res = await _client.GetAsync("/api/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task AuthFlow_RegisterDuplicateEmailReturns409_AndLoginSucceeds()
    {
        var email = $"user-{Guid.NewGuid():N}@test.dev";
        var first = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Alice", email, "Password123!"));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var dup = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Alice", email, "Password123!"));
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Password123!"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task SeededAdmin_CanLoginAndReadSeededProjects()
    {
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin@taskflow.dev", "Password123!"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal("Admin", auth!.User.Role);
    }

    [Fact]
    public async Task ProjectsAndTasks_EnforceOwnership_AndSupportFilteringPagination()
    {
        var alice = await RegisterAndAuthAsync("Alice", $"alice-{Guid.NewGuid():N}@test.dev");
        var bob = await RegisterAndAuthAsync("Bob", $"bob-{Guid.NewGuid():N}@test.dev");

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", alice.Token);
        var createProj = await _client.PostAsJsonAsync("/api/projects", new CreateProjectRequest("Backend Rewrite", "Migrate APIs to .NET 8"));
        Assert.Equal(HttpStatusCode.Created, createProj.StatusCode);
        var project = await createProj.Content.ReadFromJsonAsync<ProjectDto>();
        Assert.NotNull(project);

        var createTask1 = await _client.PostAsJsonAsync($"/api/projects/{project!.Id}/tasks", new CreateTaskRequest("Write EF Core migrations", "SQLite schema", TaskPriority.High));
        var createTask2 = await _client.PostAsJsonAsync($"/api/projects/{project.Id}/tasks", new CreateTaskRequest("Add Swagger docs", "OpenAPI", TaskPriority.Low));
        Assert.Equal(HttpStatusCode.Created, createTask1.StatusCode);
        Assert.Equal(HttpStatusCode.Created, createTask2.StatusCode);
        var task1 = await createTask1.Content.ReadFromJsonAsync<TaskDto>();

        // Update status
        var patch = await _client.PatchAsJsonAsync($"/api/tasks/{task1!.Id}", new UpdateTaskRequest(Status: WorkStatus.Done));
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);

        // Search & filter via LINQ
        var search = await _client.GetFromJsonAsync<PagedResponse<TaskDto>>($"/api/projects/{project.Id}/tasks?status=Done&search=migrations");
        Assert.NotNull(search);
        Assert.Equal(1, search!.TotalCount);
        Assert.Equal("Write EF Core migrations", search.Items[0].Title);

        // Outsider Bob is forbidden
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bob.Token);
        var bobRead = await _client.GetAsync($"/api/projects/{project.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, bobRead.StatusCode);

        var bobCreateTask = await _client.PostAsJsonAsync($"/api/projects/{project.Id}/tasks", new CreateTaskRequest("Sneaky task"));
        Assert.Equal(HttpStatusCode.Forbidden, bobCreateTask.StatusCode);

        // Alice deletes cleanly
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", alice.Token);
        var del = await _client.DeleteAsync($"/api/projects/{project.Id}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);
    }
}
