using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.Application.Interfaces;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Security;

namespace TaskManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, bool useInMemoryDatabase = false)
    {
        if (useInMemoryDatabase || string.Equals(configuration["Database:Provider"], "InMemory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddDbContext<TaskManagementDbContext>(options => options.UseInMemoryDatabase(configuration["Database:Name"] ?? "TaskManagementTests"));
        }
        else
        {
            var connectionString = configuration.GetConnectionString("TaskManagement")
                ?? throw new InvalidOperationException("Connection string 'TaskManagement' is not configured.");
            services.AddDbContext<TaskManagementDbContext>(options => options.UseSqlServer(connectionString));
        }
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddSingleton<Pbkdf2PasswordService>();
        services.AddSingleton<IPasswordService>(provider => provider.GetRequiredService<Pbkdf2PasswordService>());
        services.AddScoped<ITokenService, JwtTokenService>();
        return services;
    }
}
