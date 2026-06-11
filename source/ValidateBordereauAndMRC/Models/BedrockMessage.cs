
namespace ValidateBordereauAndMRC.Models;
public class BedrockMessage
{
    public string Model { get; set; }
    public string Id { get; set; }
    public string Type { get; set; }
    public string Role { get; set; }
    public List<BedrockContent> Content { get; set; }
}

public class BedrockContent
{
    public string Type { get; set; }
    public string Text { get; set; }
}

