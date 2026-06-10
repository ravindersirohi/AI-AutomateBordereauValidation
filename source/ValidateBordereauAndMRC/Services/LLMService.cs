
namespace ValidateBordereauAndMRC.Services;

public class LLMService
{
    private readonly IAmazonBedrockRuntime _bedrock;
    private readonly string _modelId;
    private readonly int _maxTokens;
    private readonly double _temperature;

    public LLMService(IAmazonBedrockRuntime bedrock)
    {
        _bedrock = bedrock;

        _modelId = Environment.GetEnvironmentVariable("BEDROCK_MODEL_ID")
            ?? "anthropic.claude-3-5-haiku-20241022-v1:0";

        _maxTokens = int.Parse(Environment.GetEnvironmentVariable("BEDROCK_MAX_TOKENS") ?? "2048");
        _temperature = double.Parse(Environment.GetEnvironmentVariable("BEDROCK_TEMPERATURE") ?? "0.0");
    }

    public async Task<BordereauResult> ValidateBordereauAsync(string csv)
    {
        var prompt = BuildPrompt(csv);
        var json = await InvokeClaudeAsync(prompt);

        return JsonSerializer.Deserialize<BordereauResult>(json)!;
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
    // PRIVATE: Call AWS Bedrock (Claude 3.5 Haiku/Sonnet)
    // ------------------------------------------------------------
    private async Task<string> InvokeClaudeAsync(string prompt)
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

