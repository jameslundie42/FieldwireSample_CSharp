using System.Text;
using System.Text.Json;
using static FieldwireSample_CSharp.lib.TokenManager;

namespace FieldwireSample_CSharp.lib
{
  internal class SuperClient(TokenManager token_manager, string region)
  {
    // Account & user information lives in super. It also deals with
    // generating access tokens (JWTs) for refresh tokens
    public const string API_BASE_URL = "https://client-api.super.fieldwire.com/";

    private readonly TokenManager _token_manager = token_manager; // Changed type from object to ITokenManager
    private readonly string _region = region;
    private readonly string _base_url = API_BASE_URL;

    public async Task<JsonElement> GetAsync(string url)
    {
      return await _token_manager.ExecuteWithTokenAsync(async token =>
      {
        using var httpClient = new HttpClient();
        var request = new HttpRequestMessage(HttpMethod.Get, _base_url + url);

        foreach (var header in BuildHeaders(token))
        {
          request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var responseBody = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<JsonElement>(responseBody);
      });
    }

    private static Dictionary<string, string> BuildHeaders(string token)
    {
      return new Dictionary<string, string>
            {
              { "Content-Type", "application/json"},
              { "Accept", "application/json" },
              { "Authorization", $"Bearer {token}" },

            };
    }
  }
}
