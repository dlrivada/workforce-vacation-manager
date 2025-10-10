using VacationApi.Models;

namespace VacationApi.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this WebApplication app)
    {
        // Health check endpoint simple pero completo
        app.MapGet("/health", GetHealth)
            .WithName("Health");
    }

    private static IResult GetHealth()
    {
        var response = new HealthResponse(true, DateTimeOffset.UtcNow);
        return Results.Ok(response);
    }
}
