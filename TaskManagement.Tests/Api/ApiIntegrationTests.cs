using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using TaskManagement.Application.DTOs;

namespace TaskManagement.Tests.Api;

public sealed class ApiIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Protected_tasks_endpoint_returns_standard_unauthorized_response()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/tasks");
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, content);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.False(body?.Success);
    }

    [Fact]
    public async Task Authentication_endpoints_return_429_after_ten_requests_in_one_minute()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        HttpResponseMessage? lastResponse = null;
        for (var attempt = 0; attempt < 11; attempt++)
        {
            lastResponse?.Dispose();
            lastResponse = await client.PostAsJsonAsync("/api/auth/login", new { email = "missing@example.com", password = "Passw0rd!" });
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, lastResponse!.StatusCode);
        var body = await lastResponse.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.Equal("Too many authentication attempts. Try again later.", body?.Message);
        lastResponse.Dispose();
    }

    [Fact]
    public async Task Registered_user_can_create_and_read_a_task()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var authResponse = await client.PostAsJsonAsync("/api/auth/register", new { email = "integration@example.com", password = "Passw0rd!" });
        var authContent = await authResponse.Content.ReadAsStringAsync();
        Assert.True(authResponse.StatusCode == HttpStatusCode.Created, authContent);
        var auth = await authResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        Assert.NotNull(auth?.Data);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Data!.Token);

        var createResponse = await client.PostAsJsonAsync("/api/tasks", new
        {
            title = "Integration task", description = "Created over HTTP", status = "Pending",
            dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1)
        });
        var createContent = await createResponse.Content.ReadAsStringAsync();
        Assert.True(createResponse.StatusCode == HttpStatusCode.Created, createContent);
        var created = await createResponse.Content.ReadFromJsonAsync<ApiResponse<TaskResponse>>(JsonOptions);
        Assert.Equal("Integration task", created?.Data?.Title);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1), created?.Data?.DueDate);

        var list = await client.GetFromJsonAsync<ApiResponse<TaskPageResponse<TaskResponse>>>("/api/tasks?page=1&pageSize=10", JsonOptions);
        Assert.Contains(list!.Data!.Items, task => task.Id == created!.Data!.Id);
        Assert.Equal(1, list.Data.TotalCount);

        var invalidPage = await client.GetAsync("/api/tasks?page=0&pageSize=101");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
        var overflowingPage = await client.GetAsync("/api/tasks?page=2147483647&pageSize=100");
        Assert.Equal(HttpStatusCode.BadRequest, overflowingPage.StatusCode);

        var secondAuthResponse = await client.PostAsJsonAsync("/api/auth/register", new { email = "second@example.com", password = "Passw0rd!" });
        var secondAuth = await secondAuthResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secondAuth!.Data!.Token);
        var foreignTask = await client.GetAsync($"/api/tasks/{created!.Data!.Id}");
        Assert.Equal(HttpStatusCode.NotFound, foreignTask.StatusCode);
    }
}

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "TaskManagement.Api",
            ["Jwt:Audience"] = "TaskManagement.Client",
            ["Jwt:SigningKey"] = "integration-test-signing-key-that-is-at-least-thirty-two-bytes",
            ["Jwt:ExpirationMinutes"] = "60",
            ["Database:Provider"] = "InMemory",
            ["Database:Name"] = $"api-tests-{Guid.NewGuid()}"
        }));
    }
}
