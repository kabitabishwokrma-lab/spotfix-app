using System.Net.Http.Json;
using SpotFix.Contracts;

namespace SpotFix.Mobile.Core.Api;

public interface IApiStatusClient
{
    Task<bool> IsAvailableAsync();
}

public sealed class ApiStatusClient(HttpClient http) : IApiStatusClient
{
    public async Task<bool> IsAvailableAsync()
    {
        try
        {
            var health = await http.GetFromJsonAsync<HealthResponse>("health");
            return health?.Status == "ok";
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            return false;
        }
    }
}
