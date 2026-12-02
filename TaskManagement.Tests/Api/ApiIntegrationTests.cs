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

public sealed class ApiIntegrationTests : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
    private readonly HttpClient _client;
    public ApiIntegrationTests(ApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Protected_tasks_endpoint_returns_standard_unauthorized_response()
    {
        var response = await _client.GetAsync("/api/tasks");
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, content);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.False(body?.Success);
    }

    [Fact]
    public async Task Registered_user_can_create_and_read_a_task()
    {
        var authResponse = await _client.PostAsJsonAsync("/api/auth/register", new { email = "integration@example.com", password = "Passw0rd!" });
        var authContent = await authResponse.Content.ReadAsStringAsync();
        Assert.True(authResponse.StatusCode == HttpStatusCode.OK, authContent);
        var auth = await authResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        Assert.NotNull(auth?.Data);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Data!.Token);

        var createResponse = await _client.PostAsJsonAsync("/api/tasks", new
        {
            title = "Integration task", description = "Created over HTTP", status = "Pending",
            dueDate = DateTimeOffset.UtcNow.AddDays(1)
        });
        var createContent = await createResponse.Content.ReadAsStringAsync();
        Assert.True(createResponse.StatusCode == HttpStatusCode.Created, createContent);
        var created = await createResponse.Content.ReadFromJsonAsync<ApiResponse<TaskResponse>>(JsonOptions);
        Assert.Equal("Integration task", created?.Data?.Title);

        var list = await _client.GetFromJsonAsync<ApiResponse<IReadOnlyList<TaskResponse>>>("/api/tasks", JsonOptions);
        Assert.Contains(list!.Data!, task => task.Id == created!.Data!.Id);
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
