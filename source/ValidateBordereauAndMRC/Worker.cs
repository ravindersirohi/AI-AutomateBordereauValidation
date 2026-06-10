using Amazon;
using Amazon.S3;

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

                _logger.LogInformation("Configs : {bucket} {key}", bucket, key);

                await Task.Delay(10000, stoppingToken);
            }
        }
    }
}
