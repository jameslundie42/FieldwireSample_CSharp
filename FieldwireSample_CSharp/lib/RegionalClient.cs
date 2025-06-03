using System.Text;
using System.Text.Json;

namespace FieldwireSample_CSharp.lib
{
  internal class RegionalClient
  {
    public const string REGION_EU = "eu";
    public const string REGION_US = "us";

    // Our regional instances (EU & US) store the project data, account
    // templates, checklists etc.
    public const string API_BASE_URL_EU = "https://client-api.eu.fieldwire.com/api/v3/";
    public const string API_BASE_URL_US = "https://client-api.us.fieldwire.com/api/v3/";

    private readonly TokenManager _token_manager;
    private readonly string _base_url;
    private readonly string? region;

    public RegionalClient(TokenManager tokenManager, string region) // Updated parameter type
    {
      _token_manager = tokenManager;
      if (region == REGION_EU)
      { _base_url = API_BASE_URL_EU; }
      else if (region == REGION_US)
      { _base_url = API_BASE_URL_US; }
      else
      { throw new ArgumentException("unrecognized FW region: " + region); }
    }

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

    public async Task<JsonElement> PostAsync(string url, object body)
    {
      return await _token_manager.ExecuteWithTokenAsync(async token =>
      {
        using var httpClient = new HttpClient();
        var request = new HttpRequestMessage(HttpMethod.Post, _base_url + url);
        foreach (var header in BuildHeaders(token))
        {
          request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var responseBody = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<JsonElement>(responseBody);
      });
    }

    public async Task<JsonElement> PatchAsync(string url, object body)
    {
      return await _token_manager.ExecuteWithTokenAsync(async token =>
      {
        using var httpClient = new HttpClient();
        var request = new HttpRequestMessage(HttpMethod.Patch, _base_url + url);
        foreach (var header in BuildHeaders(token))
        {
          request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var responseBody = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<JsonElement>(responseBody);
      });
    }

    public async Task<string?> UploadFileAsync(string localFilePath)
    {
      // Step 1: Call Fieldwire server to get S3 upload info
      JsonElement awsPostToken = await PostAsync("aws_post_tokens", new { });

      string s3PostAddress = awsPostToken.GetProperty("post_address").GetString()!;
      JsonElement s3PostParams = awsPostToken.GetProperty("post_parameters");

      // Step 2: Prepare multipart form data for S3
      using HttpClient httpClient = new();
      using MultipartFormDataContent form = [];

      // Add S3 parameters to the form
      foreach (JsonProperty param in s3PostParams.EnumerateObject())
      {
        form.Add(new StringContent(param.Value.GetString() ?? ""), param.Name);
      }

      // Add the file
      string? fileName = Path.GetFileName(localFilePath);
      FileStream fileStream = File.OpenRead(localFilePath);
      form.Add(new StreamContent(fileStream), "file", fileName);

      // Step 3: Upload to S3
      var response = await httpClient.PostAsync(s3PostAddress + "/", form);

      if (response.IsSuccessStatusCode)
      {
        string s3Key = s3PostParams.GetProperty("key").GetString()!.Replace("${filename}", fileName);
        return $"{s3PostAddress}/{s3Key}";
      }
      else
      {
        // 403: forbidden (attributes modified), 400: bad request (token expired or file oversized)
        return null;
      }
    }

    private static Dictionary<string, string> BuildHeaders(string token)
    {
      return new Dictionary<string, string>
            {
              { "Authorization", $"Bearer {token}" },
              { "Accept", "application/json" }
            };
    }
  }
}
