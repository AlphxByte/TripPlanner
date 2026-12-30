using System.Text.Json.Serialization;

namespace TripPlanner.Services;

// Request-ul catre Google AI
public class GoogleAiRequest
{
    [JsonPropertyName("contents")]
    public List<GoogleAiContent> Contents { get; set; } = new();

    [JsonPropertyName("generationConfig")]
    public GoogleAiGenerationConfig? GenerationConfig { get; set; }
}

// Continutul unui mesaj
public class GoogleAiContent
{
    [JsonPropertyName("parts")]
    public List<GoogleAiPart> Parts { get; set; } = new();
}

// O parte din continut (text, imagine etc.)
public class GoogleAiPart
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

// Configurari pentru generarea raspunsului
public class GoogleAiGenerationConfig
{
    [JsonPropertyName("maxOutputTokens")]
    public int MaxOutputTokens { get; set; } = 1024;

    // tipul raspunsului: il lasam null, rezumatul e text liber
    [JsonPropertyName("responseMimeType")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ResponseMimeType { get; set; }
}

// Raspunsul de la Google AI
public class GoogleAiResponse
{
    [JsonPropertyName("candidates")]
    public List<GoogleAiCandidate>? Candidates { get; set; }
}

// Un candidat din raspuns (Google AI poate intoarce mai multi candidati)
public class GoogleAiCandidate
{
    [JsonPropertyName("content")]
    public GoogleAiContent? Content { get; set; }
}