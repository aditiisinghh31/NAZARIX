using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Nazarix.Api.Middleware;
using Serilog;
using Serilog.Events;

namespace Nazarix.UnitTests;

public sealed class LoggingConfigurationTests
{
    [Fact]
    public void AppsettingsSerilogConfiguration_BuildsRollingFileLoggerAndRespectsLevels()
    {
        var tempLogDir = Path.Combine(Path.GetTempPath(), $"nazarix-log-unit-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempLogDir);
        var logFilePath = Path.Combine(tempLogDir, "nazarix-.log");

        try
        {
            var appSettingsPath = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Nazarix.Api", "appsettings.json"));

            var config = new ConfigurationBuilder()
                .AddJsonFile(appSettingsPath, optional: false)
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Serilog:WriteTo:1:Args:path"] = logFilePath
                })
                .Build();

            Assert.Equal("Information", config["Serilog:MinimumLevel:Default"]);
            Assert.Equal("Warning", config["Serilog:MinimumLevel:Override:Microsoft.AspNetCore"]);

            using (var logger = new LoggerConfiguration()
                .ReadFrom.Configuration(config)
                .CreateLogger())
            {
                logger.Information("Structured audit check {CorrelationId}", "corr-123");
            }

            var createdFiles = Directory.GetFiles(tempLogDir, "nazarix-*.log");
            Assert.NotEmpty(createdFiles);
            var content = File.ReadAllText(createdFiles[0]);
            Assert.Contains("Structured audit check", content);
            Assert.Contains("corr-123", content);
        }
        finally
        {
            if (Directory.Exists(tempLogDir))
            {
                Directory.Delete(tempLogDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task CorrelationIdMiddleware_PreservesSafeHeaderAndRejectsUnsafeHeader()
    {
        var safeContext = new DefaultHttpContext();
        safeContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = "req-abc-123";

        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);
        await middleware.InvokeAsync(safeContext);

        Assert.Equal("req-abc-123", safeContext.Items[CorrelationIdMiddleware.HeaderName]);

        var unsafeContext = new DefaultHttpContext();
        unsafeContext.TraceIdentifier = "trace-fallback";
        unsafeContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = "bad value with spaces!";

        await middleware.InvokeAsync(unsafeContext);
        Assert.Equal("trace-fallback", unsafeContext.Items[CorrelationIdMiddleware.HeaderName]);
    }

    [Fact]
    public async Task GlobalExceptionHandler_LogsExceptionWithCorrelationIdWithoutHandlingResponse()
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionHandler>>();
        var handler = new GlobalExceptionHandler(loggerMock.Object);

        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/v1/evidence";
        context.Items[CorrelationIdMiddleware.HeaderName] = "corr-err-1";

        var handled = await handler.TryHandleAsync(
            context,
            new InvalidOperationException("Boom"),
            CancellationToken.None);

        Assert.False(handled);
        loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("corr-err-1")),
                It.IsAny<InvalidOperationException>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
