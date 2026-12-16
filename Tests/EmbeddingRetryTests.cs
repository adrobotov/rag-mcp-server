using RagServer.Services;
using Xunit;

namespace RagServer.Tests;

public class EmbeddingRetryTests
{
    private static readonly TimeSpan Fast = TimeSpan.FromMilliseconds(1);

    private static async Task<int> CountAttemptsAsync(int failuresBeforeSuccess, int maxAttempts)
    {
        var attempts = 0;
        var failures = failuresBeforeSuccess;
        await EmbeddingService.WithRetriesAsync(() =>
        {
            attempts++;
            if (failures > 0)
            {
                failures--;
                return Task.FromException<int>(new HttpRequestException("connection refused"));
            }
            return Task.FromResult(42);
        }, CancellationToken.None, maxAttempts: maxAttempts, baseDelay: Fast);
        return attempts;
    }

    [Fact]
    public async Task TransientFailuresAreRetriedUntilSuccess()
    {
        var attempts = await CountAttemptsAsync(failuresBeforeSuccess: 2, maxAttempts: 4);

        Assert.Equal(3, attempts); // two failures, then success
    }

    [Fact]
    public async Task PermanentFailuresStopAfterMaxAttempts()
    {
        await Assert.ThrowsAsync<HttpRequestException>(() => CountAttemptsAsync(
            failuresBeforeSuccess: int.MaxValue, maxAttempts: 3));
    }

    [Fact]
    public async Task NonTransientErrorsAreNotRetried()
    {
        var attempts = 0;
        await Assert.ThrowsAsync<FormatException>(() => EmbeddingService.WithRetriesAsync(() =>
        {
            attempts++;
            return Task.FromException<int>(new FormatException("bad model response"));
        }, CancellationToken.None, maxAttempts: 4, baseDelay: Fast));

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task CancelledTokenStopsRetrying()
    {
        using var cts = new CancellationTokenSource();
        var attempts = 0;

        // The caller's cancellation makes the retry filter bail out with the original exception.
        await Assert.ThrowsAsync<HttpRequestException>(() => EmbeddingService.WithRetriesAsync(() =>
        {
            attempts++;
            cts.Cancel(); // simulate the caller giving up mid-flight
            return Task.FromException<int>(new HttpRequestException("connection refused"));
        }, cts.Token, maxAttempts: 5, baseDelay: Fast));

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task SuccessOnFirstAttemptSkipsDelay()
    {
        var attempts = 0;
        var result = await EmbeddingService.WithRetriesAsync(() =>
        {
            attempts++;
            return Task.FromResult("ok");
        }, CancellationToken.None, baseDelay: Fast);

        Assert.Equal("ok", result);
        Assert.Equal(1, attempts);
    }
}