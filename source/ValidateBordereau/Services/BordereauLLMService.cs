
namespace ValidateBordereau.Services;

public class BordereauLLMService : IBordereauLLMService
{
  private readonly ILogger<BordereauLLMService> _logger;
    private readonly IAmazonBedrockRuntime _bedrock;
    private readonly string _modelId;
    private readonly int _maxTokens;
    private readonly double _temperature;

  public BordereauLLMService(ILogger<BordereauLLMService> logger, IAmazonBedrockRuntime bedrock)
  {
    _logger = logger;
        _bedrock = bedrock;
        _maxTokens = int.Parse(Environment.GetEnvironmentVariable("BEDROCK_MAX_TOKENS") ?? "2048");
        _temperature = double.Parse(Environment.GetEnvironmentVariable("BEDROCK_TEMPERATURE") ?? "0.0");
        _modelId = Environment.GetEnvironmentVariable("BEDROCK_PROFILE_ARN")!;
        if (string.IsNullOrWhiteSpace(_modelId))
            throw new Exception("Missing BEDROCK_PROFILE_ARN environment variable.");        
    }

    public async Task<BordereauResult> ValidateBordereauAsync(string csv)
    {
        var prompt = BuildPrompt(csv);
        var rawJson = await InvokeClaudeAsync(prompt);

        var envelope = JsonSerializer.Deserialize<BedrockMessage>(rawJson, JsonSerializerDefaults.Options)!;

        var text = envelope.Content[0].Text;

        var cleaned = text
            .Replace("```json", "")
            .Replace("```", "")
            .Trim();

        var result = JsonSerializer.Deserialize<BordereauResult>(cleaned, JsonSerializerDefaults.Options);

        return result!;
    }

    private string BuildPrompt(string csv)
    {
        var safeCsv = csv.Replace("```", "");

        return $@"
You are a London Market bordereau validator.
Return STRICT JSON only. No explanations. No commentary.

Validate the following CSV data:
{safeCsv}
Return JSON in this exact structure:
{{
  ""isValid"": true/false,
  ""errors"": [
    {{ ""row"": number, ""field"": string, ""message"": string }}
  ],
  ""warnings"": [
    {{ ""row"": number, ""field"": string, ""message"": string }}
  ],
  ""summary"": string
}}
";
    }

    // ------------------------------------------------------------
    // PRIVATE: Call AWS Bedrock (Claude Haiku/Sonnet)
    // ------------------------------------------------------------
    private async Task<string> InvokeClaudeAsync(string prompt)
    {
        try
        {

            var escapedPrompt = Escape(prompt);

            var body = $@"
{{
  ""anthropic_version"": ""bedrock-2023-05-31"",
  ""max_tokens"": {_maxTokens},
  ""temperature"": {_temperature},
  ""messages"": [
    {{
      ""role"": ""user"",
      ""content"": ""{escapedPrompt}""
    }}
  ]
}}
";

            var request = new InvokeModelRequest
            {
                ModelId = _modelId,
                ContentType = "application/json",
                Accept = "application/json",
                Body = new MemoryStream(Encoding.UTF8.GetBytes(body))
            };

            var response = await _bedrock.InvokeModelAsync(request);
            return Encoding.UTF8.GetString(response.Body.ToArray());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "InvokeClaudeAsync failed unexpectedly");
            throw;
        }
    }

    // ------------------------------------------------------------
    // PRIVATE: Escape JSON safely
    // ------------------------------------------------------------
    private string Escape(string s)
    {
        return s
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n")
            .Replace("\r", "\\r");
    }
}

