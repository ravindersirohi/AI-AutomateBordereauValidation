
using ValidateBordereau.Services;

namespace ValidateBordereau;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IAmazonS3 _s3Client;
    private readonly IBordereauLLMService _llm;

    // Production constructor: will create a real S3 client when none provided
    public Worker(ILogger<Worker> logger, IBordereauLLMService llm) : this(logger, llm, null)
    {
    }

    // Testable constructor: allows injecting a fake IAmazonS3
    public Worker(ILogger<Worker> logger, IBordereauLLMService llm, IAmazonS3? s3Client)
    {
        _logger = logger;
        _llm = llm;
        _s3Client = s3Client ?? new AmazonS3Client(RegionEndpoint.EUWest2);
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {

        var bucket = Environment.GetEnvironmentVariable("S3_BUCKET");
        var key = Environment.GetEnvironmentVariable("S3_OBJECT_KEY");

        _logger.LogInformation("Bucket={bucket}, Key={key}", bucket, key);

        if ((string.IsNullOrWhiteSpace(bucket) || string.IsNullOrWhiteSpace(key)))
            _logger.LogWarning("No S3 event data provided. Exiting.");
        else
            await HandleAsync(bucket, key);

    }

    // Public helper for tests: run a single validation cycle for the given bucket/key
    public async Task RunOnceAsync(string bucket, string key)
    {
        await HandleAsync(bucket, key);
    }
    private async Task HandleAsync(string bucket, string key)
    {
        try
        {
            _logger.LogInformation($"Processing file: {bucket}/{key}");

            var csv = await LoadCsvFromS3(bucket, key);

            // Run your validation logic
            var result = await _llm.ValidateBordereauAsync(csv);

            // Move file based on validation result
            if (result.IsValid)
            {
                _logger.LogInformation("Validation success for {key}", key);
                await MoveFileAsync(bucket, key, result.IsValid);
            }
            else
            {
                _logger.LogWarning("Invalid bordereau - {key}", key);

                var rawResponse = JsonSerializer.Serialize(result)!;
                await SaveErrorResultAsync(bucket, key, rawResponse);

                await MoveFileAsync(bucket, key, result.IsValid);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Validation failed unexpectedly");

            // Move to failed folder
            await MoveFileAsync(bucket, key, false);
        }
    }

    private async Task MoveFileAsync(string bucket, string sourceKey, bool isSuccess)
    {
        var destinationPrefix = isSuccess ? "bordereau/processed/" : "bordereau/failed/";
        var fileName = Path.GetFileName(sourceKey);
        var destinationKey = $"{destinationPrefix}{fileName}";

        // 1. Copy the file
        var copyRequest = new CopyObjectRequest
        {
            SourceBucket = bucket,
            SourceKey = sourceKey,
            DestinationBucket = bucket,
            DestinationKey = destinationKey
        };

        await _s3Client.CopyObjectAsync(copyRequest);

        // 2. Delete the original
        var deleteRequest = new DeleteObjectRequest
        {
            BucketName = bucket,
            Key = sourceKey
        };

        await _s3Client.DeleteObjectAsync(deleteRequest);

        _logger.LogInformation($"Moved file from {sourceKey} → {destinationKey}");
    }

    private async Task<string> LoadCsvFromS3(string bucket, string key)
    {
        using var response = await _s3Client.GetObjectAsync(bucket, key);

        using var stream = response.ResponseStream;
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        var csv = await reader.ReadToEndAsync();

        // Normalise line endings and remove BOM if present
        csv = csv.Replace("\r\n", "\n").Replace("\r", "\n");
        csv = csv.Trim('\uFEFF'); // remove BOM

        return csv;
    }

    private async Task SaveErrorResultAsync(string bucket, string key, string rawResponse)
    {

        var fileName = Path.GetFileName(key);

        var errorKey = $"bordereau/errors/{DateTime.UtcNow:yyyyMMdd}/{fileName}.json";
        var putRequest = new PutObjectRequest
        {
            BucketName = bucket,
            Key = errorKey,
            ContentBody = rawResponse,
            ContentType = "application/json"
        };
        await _s3Client.PutObjectAsync(putRequest);
    }

}
