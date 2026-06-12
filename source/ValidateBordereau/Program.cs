
using ValidateBordereau;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddEnvironmentVariables();

builder.Services.AddHostedService<Worker>();

builder.Services.AddSingleton<IAmazonBedrockRuntime>(new AmazonBedrockRuntimeClient(RegionEndpoint.EUWest2));

builder.Services.AddSingleton<ValidateBordereau.Services.IBordereauLLMService, ValidateBordereau.Services.BordereauLLMService>();

var host = builder.Build();
host.Run();
