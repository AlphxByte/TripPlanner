using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TripPlanner.Services;

// Rezultatul generarii rezumatului, intors de serviciu catre aplicatie
public class SummaryResult
{
    public string Summary { get; set; } = string.Empty; // textul rezumatului

    public bool Success { get; set; } = false;

    public string? ErrorMessage { get; set; }
}

// Interfata serviciului: Controller-ele depind de interfata, nu de o implementare anume;
// implementarea (OpenAI sau Google AI) se alege in Program.cs
public interface IAiSummaryService
{
    Task<SummaryResult> GenerateSummaryAsync(string prompt);
}

// Implementarea serviciului de rezumare folosind API-ul Google AI (Gemini)
// (VEZI Curs 11 – Schimbarea serviciului AI cu un alt serviciu)
public class GoogleAiModel : IAiSummaryService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly ILogger<GoogleAiModel> _logger;

    // URL-ul de baza pentru API-ul Google Generative AI
    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/";

    // Modelul folosit (lista modelelor: https://ai.google.dev/gemini-api/docs/models)
    private const string ModelName = "gemini-3.5-flash-lite";

    // HttpClient-ul este primit prin constructor, de la IHttpClientFactory
    // (serviciul este inregistrat cu AddHttpClient in Program.cs)
    public GoogleAiModel(HttpClient httpClient, IConfiguration configuration,
        ILogger<GoogleAiModel> logger)
    {
        _httpClient = httpClient;

        // cheia API se citeste din configuratie (appsettings.json, sectiunea GoogleAI);
        // daca lipseste, rezumatul nu se genereaza, iar aplicatia functioneaza in continuare
        _apiKey = configuration["GoogleAI:ApiKey"] ?? string.Empty;
        _logger = logger;

        // Configurare HttpClient pentru Google AI API:
        // cheia se trimite in header-ul x-goog-api-key (nu in URL)
        _httpClient.DefaultRequestHeaders.Add("x-goog-api-key", _apiKey);
        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));

        // daca API-ul nu raspunde in 20 de secunde, cererea se opreste
        // (altfel, utilizatorul ar astepta implicit pana la 100 de secunde)
        _httpClient.Timeout = TimeSpan.FromSeconds(60);
    }

    public async Task<SummaryResult> GenerateSummaryAsync(string prompt)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogWarning("GoogleAI:ApiKey is not configure in appsettings.json");
            return new SummaryResult
            {
                Success = false,
                ErrorMessage = "The API Key was not configured"
            };
        }

        try
        {
            // Construim request-ul pentru Google AI API
            // Structura: "contents" si "parts"
            // Rezumatul este text liber, deci NU setam responseMimeType = "application/json"
            var requestBody = new GoogleAiRequest
            {
                Contents = new List<GoogleAiContent>
                {
                    new GoogleAiContent
                    {
                        Parts = new List<GoogleAiPart>
                        {
                            new GoogleAiPart { Text = prompt }
                        }
                    }
                },
                // Configurari pentru generare: limita de tokeni include si
                // tokenii de „gandire” (thinking) ai modelului;
                // temperatura ramane cea implicita, recomandata pentru modelele Gemini 3
                GenerationConfig = new GoogleAiGenerationConfig
                {
                    MaxOutputTokens = 4096
                }
            };

            var jsonContent = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            // Construim URL-ul complet: modelul si metoda generateContent
            var requestUrl = $"{BaseUrl}{ModelName}:generateContent";

            _logger.LogInformation("We send the summary-generation request to the Google AI API.");

            // Trimitem request-ul catre Google AI API
            var response = await _httpClient.PostAsync(requestUrl, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Error Google AI API: {StatusCode} - {Content}",
                    response.StatusCode, responseContent);
                return new SummaryResult
                {
                    Success = false,
                    ErrorMessage = $"Eroare API: {response.StatusCode}"
                };
            }

            // Parsam raspunsul de la Google AI
            // Structura: candidates[0].content.parts[0].text
            var googleResponse = JsonSerializer.Deserialize<GoogleAiResponse>(responseContent);
            var parts = googleResponse?.Candidates?.FirstOrDefault()?.Content?.Parts;
            var assistantMessage = parts == null ? null : string.Concat(parts.Select(p => p.Text));

            if (string.IsNullOrEmpty(assistantMessage))
            {
                return new SummaryResult
                {
                    Success = false,
                    ErrorMessage = "Empty response from the API"
                };
            }

            _logger.LogInformation("Google AI response received");

            return new SummaryResult
            {
                Summary = assistantMessage,
                Success = true
            };
        }
        catch (Exception ex)
        {
            // erori de retea, timeout, raspuns care nu este JSON etc.
            _logger.LogError(ex, "Error generating the summary");
            return new SummaryResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }
}