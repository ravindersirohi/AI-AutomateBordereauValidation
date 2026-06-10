using ValidateBordereauAndMRC;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

builder.Services.AddSingleton<IAmazonBedrockRuntime>(
    new AmazonBedrockRuntimeClient(RegionEndpoint.EUWest2));

builder.Services.AddSingleton<LLMService>();

var host = builder.Build();
host.Run();
