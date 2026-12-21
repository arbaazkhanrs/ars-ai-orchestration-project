using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Backend.Services
{
    public class GeminiService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly string _apiUrl;

        public GeminiService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            if (!_httpClient.DefaultRequestHeaders.Contains("User-Agent"))
            {
                _httpClient.DefaultRequestHeaders.Add("User-Agent", "aistudio-build");
            }
            _configuration = configuration;
            _apiUrl = configuration["Gemini:ApiUrl"] ?? "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent";
        }

        public async Task<T> GenerateJsonAsync<T>(string prompt)
        {
            var apiKey = _configuration["GEMINI_API_KEY"]?.Trim();
            if (string.IsNullOrEmpty(apiKey))
            {
                apiKey = _configuration["Gemini:ApiKey"]?.Trim();
            }
            if (string.IsNullOrEmpty(apiKey))
            {
                throw new InvalidOperationException("Set GEMINI_API_KEY in the server environment before running orchestration.");
            }

            var requestBody = new
            {
                contents = new[]
                {
                    new 
                    { 
                        role = "user",
                        parts = new[] { new { text = prompt } } 
                    }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json"
                }
            };

            var jsonRequest = JsonConvert.SerializeObject(requestBody);
            using var request = new HttpRequestMessage(HttpMethod.Post, _apiUrl);
            request.Headers.Add("x-goog-api-key", apiKey);
            request.Content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"Gemini returned HTTP {(int)response.StatusCode}. Check the server configuration and try again.");
            }

            var jsonResponse = await response.Content.ReadAsStringAsync();
            JObject? dynamicResponse;
            try
            {
                dynamicResponse = JsonConvert.DeserializeObject<JObject>(jsonResponse);
            }
            catch (JsonException)
            {
                throw new InvalidOperationException("Gemini returned an invalid response.");
            }
            
            var text = dynamicResponse?["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString();
            
            if (string.IsNullOrEmpty(text))
            {
                throw new Exception("Empty response from Gemini (check for safety filters)");
            }

            // Robust JSON extraction: Find the first '{' and the last '}'
            int firstBrace = text.IndexOf('{');
            int lastBrace = text.LastIndexOf('}');

            if (firstBrace != -1 && lastBrace != -1 && lastBrace > firstBrace)
            {
                text = text.Substring(firstBrace, lastBrace - firstBrace + 1);
            }

            try
            {
                // Use System.Text.Json for the returned object so ASP.NET Core can serialize it correctly
                var options = new System.Text.Json.JsonSerializerOptions { 
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true,
                    ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip
                };
                return System.Text.Json.JsonSerializer.Deserialize<T>(text, options) ?? throw new Exception("Deserialized object was null");
            }
            catch (System.Text.Json.JsonException)
            {
                throw new InvalidOperationException("Gemini returned invalid agent JSON.");
            }
        }
    }
}
