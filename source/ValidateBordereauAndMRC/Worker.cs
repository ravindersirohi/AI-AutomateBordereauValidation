using Amazon;
using Amazon.S3;
using Amazon.S3.Model;

namespace ValidateBordereauAndMRC
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IAmazonS3 _s3Client;
        public Worker(ILogger<Worker> logger)
        {
            _logger = logger;
            _s3Client = new AmazonS3Client(RegionEndpoint.EUWest2);
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
                }

                var bucket = Environment.GetEnvironmentVariable("S3_BUCKET");
                var key = Environment.GetEnvironmentVariable("S3_OBJECT_KEY");

                _logger.LogInformation($"Bucket={bucket}, Key={key}");

                if (!(string.IsNullOrWhiteSpace(bucket) || string.IsNullOrWhiteSpace(key)))
                {
                    await HandleAsync(bucket, key);
                }
                else
                {
                    _logger.LogInformation("bucket or key is null or empty!");
                } 

                await Task.Delay(10000, stoppingToken);
            }
        }

        public async Task HandleAsync(string bucket, string key)
        {
            _logger.LogInformation($"Processing file: {bucket}/{key}");

            bool isValid = false;

            try
            {
                // Run your validation logic
                isValid = await ValidateBordereauAsync(bucket, key);

                // Move file based on validation result
                await MoveFileAsync(bucket, key, isValid);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Validation failed unexpectedly");

                // Move to failed folder
                await MoveFileAsync(bucket, key, false);
            }
        }

        public async Task MoveFileAsync(string bucket, string sourceKey, bool isSuccess)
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

        public async Task<bool> ValidateBordereauAsync(string bucket, string sourceKey)
        {
            _logger.LogInformation($"ValidateBordereau from {bucket}!");

            //TODO

            return true;
        }
    }
}
