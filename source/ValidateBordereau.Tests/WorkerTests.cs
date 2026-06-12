using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Xunit;
using ValidateBordereau.Models;
using Amazon.S3.Model;
using Moq;
using ValidateBordereau.Services;
using Microsoft.Extensions.Logging;

namespace ValidateBordereau.Tests;

public class WorkerTests
{
    [Fact]
    public async Task RunOnceAsync_WhenValidationSucceeds_MovesToProcessed()
    {
        // Arrange
        var csvContent = "PolicyNumber,Premium,CoverageStartDate\nP1,100,2023-01-01";

        var s3Mock = new Mock<Amazon.S3.IAmazonS3>();

        // Setup GetObjectAsync to return the CSV content
        var getResp = new GetObjectResponse
        {
            ResponseStream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent))
        };
        s3Mock.Setup(s => s.GetObjectAsync(It.IsAny<string>(), It.IsAny<string>(), default))
            .ReturnsAsync(getResp);

        // Capture copy requests
        CopyObjectRequest? capturedCopy = null;
        s3Mock.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), default))
            .Callback<CopyObjectRequest, System.Threading.CancellationToken>((req, _) => capturedCopy = req)
            .ReturnsAsync(new CopyObjectResponse());

        s3Mock.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), default))
            .ReturnsAsync(new DeleteObjectResponse());

        var llmMock = new Mock<IBordereauLLMService>();
        llmMock.Setup(m => m.ValidateBordereauAsync(It.IsAny<string>()))
            .ReturnsAsync(new BordereauResult { IsValid = true });

        var logger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger<Worker>();

        var worker = new Worker(logger, llmMock.Object, s3Mock.Object);

        // Act
        await worker.RunOnceAsync("my-bucket", "bordereau/incoming/sample.csv");

        // Assert
        Assert.NotNull(capturedCopy);
        Assert.Equal("my-bucket", capturedCopy.SourceBucket);
        Assert.Equal("bordereau/incoming/sample.csv", capturedCopy.SourceKey);
        Assert.Equal("my-bucket", capturedCopy.DestinationBucket);
        Assert.StartsWith("bordereau/processed/", capturedCopy.DestinationKey);
    }

    [Fact]
    public async Task RunOnceAsync_WhenValidationFails_SavesErrorAndMovesToFailed()
    {
        // Arrange
        var csvContent = "PolicyNumber,Premium,CoverageStartDate\nP1,NA,2023-01-01";

        var s3Mock = new Mock<Amazon.S3.IAmazonS3>();

        var getResp = new GetObjectResponse
        {
            ResponseStream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent))
        };
        s3Mock.Setup(s => s.GetObjectAsync(It.IsAny<string>(), It.IsAny<string>(), default))
            .ReturnsAsync(getResp);

        PutObjectRequest? putReq = null;
        s3Mock.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), default))
            .Callback<PutObjectRequest, System.Threading.CancellationToken>((r, _) => putReq = r)
            .ReturnsAsync(new PutObjectResponse());

        CopyObjectRequest? capturedCopy = null;
        s3Mock.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), default))
            .Callback<CopyObjectRequest, System.Threading.CancellationToken>((req, _) => capturedCopy = req)
            .ReturnsAsync(new CopyObjectResponse());

        s3Mock.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), default))
            .ReturnsAsync(new DeleteObjectResponse());

        var llmMock = new Mock<IBordereauLLMService>();
        llmMock.Setup(m => m.ValidateBordereauAsync(It.IsAny<string>()))
            .ReturnsAsync(new BordereauResult { IsValid = false, Errors = new System.Collections.Generic.List<RowError> { new RowError { Row = 1, Field = "Premium", Message = "Invalid number" } } });

        var logger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger<Worker>();

        var worker = new Worker(logger, llmMock.Object, s3Mock.Object);

        // Act
        await worker.RunOnceAsync("my-bucket", "bordereau/incoming/sample.csv");

        // Assert
        Assert.NotNull(putReq);
        Assert.NotNull(capturedCopy);
        Assert.StartsWith("bordereau/errors/", putReq.Key);
        Assert.StartsWith("bordereau/failed/", capturedCopy.DestinationKey);
    }
}
