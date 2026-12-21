using System.Net.Http.Json;
using System.Text.Json;

namespace Backend.Services;

public sealed class GeminiService(HttpClient http, IConfiguration configuration)
{
    private static readonly JsonSerializerOptions ResponseOptions = new(JsonSerializerDefaults.Web);

    public async Task<T> GenerateJsonAsync<T>(string prompt, CancellationToken cancellationToken)
    {
        var key = configuration["GEMINI_API_KEY"]?.Trim();
        if (string.IsNullOrEmpty(key)) key = configuration["Gemini:ApiKey"]?.Trim();
        if (string.IsNullOrEmpty(key))
            throw new PipelineException("Set GEMINI_API_KEY in the backend environment to use Gemini mode.");

        var model = configuration["Gemini:Model"] ?? "gemini-3.8-flash";
        var endpoint = "https://generativelanguage.googleapis.com/v1beta/models/" +
            Uri.EscapeDataString(model) + ":generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Add("x-goog-api-key", key);
        request.Content = JsonContent.Create(new
        {
            contents = new[] { new { role = "user", parts = new[] { new { text = prompt } } } },
            generationConfig = new { responseMimeType = "application/json" }
        });

        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new PipelineException($"Gemini returned HTTP {(int)response.StatusCode}. Check the model, API key, and quota.");

        try
        {
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            var text = document.RootElement.GetProperty("candidates")[0]
                .GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            if (string.IsNullOrWhiteSpace(text))
                throw new PipelineException("Gemini returned an empty report section.");
            return JsonSerializer.Deserialize<T>(text, ResponseOptions)
                ?? throw new PipelineException("Gemini returned an empty report section.");
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or
            ArgumentOutOfRangeException or InvalidOperationException)
        {
            throw new PipelineException("Gemini returned an incomplete or invalid report section.");
        }
    }
}

public sealed class PipelineException(string message) : Exception(message);
