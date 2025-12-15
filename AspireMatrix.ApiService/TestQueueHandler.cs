namespace AspireMatrix.ApiService;

public class TestQueueHandler(ILogger<TestQueueHandler> logger)
{
    public Task Handle(string message)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Received message from test-queue: {Message}", message);
        }
        return Task.CompletedTask;
    }
}
