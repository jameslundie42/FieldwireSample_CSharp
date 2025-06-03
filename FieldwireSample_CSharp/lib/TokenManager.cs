using System.Net;
using System.Text.Json;

namespace FieldwireSample_CSharp.lib
{
  internal class TokenManager(string accessToken, string refreshToken)
  {
    private string? _accessToken = accessToken ?? throw new ArgumentNullException(nameof(accessToken));
    private readonly string? _refreshToken = refreshToken;

    // The delegate represents the operation to perform with the access token.
    // T is the return type of the operation.
    public async Task<T> ExecuteWithTokenAsync<T>(Func<string, Task<T>> operation)
    {
      if (_accessToken == null)
      {
        throw new InvalidOperationException("Access token is null.");
      }

      try
      {
        return await operation(_accessToken);
      }
      catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
      {
        Console.WriteLine("Received 401 from the server. Trying to refresh token");

        await RefreshAsync();

        Console.WriteLine("Token successfully refreshed. Retrying call");

        if (_accessToken == null)
        {
          throw new InvalidOperationException("Access token is null after refresh.");
        }

        return await operation(_accessToken);
      }
    }

    private async Task RefreshAsync()
    {
      if (_refreshToken == null)
      {
        throw new InvalidOperationException("Refresh token is null.");
      }

      using HttpClient httpClient = new();
      string requestBody = JsonSerializer.Serialize(new { api_token = _refreshToken });
      StringContent content = new(requestBody, System.Text.Encoding.UTF8, "application/json");

      HttpResponseMessage response = await httpClient.PostAsync(SuperClient.API_BASE_URL + "api_keys/jwt", content);
      response.EnsureSuccessStatusCode();

      string? responseBody = await response.Content.ReadAsStringAsync();
      using JsonDocument doc = JsonDocument.Parse(responseBody);
      _accessToken = doc.RootElement.GetProperty("access_token").GetString();
    }

    // Added ITokenManager interface definition
    public interface ITokenManager
    {
      Task<T> ExecuteWithToken<T>(Func<string, Task<T>> action);
    }
  }
}
