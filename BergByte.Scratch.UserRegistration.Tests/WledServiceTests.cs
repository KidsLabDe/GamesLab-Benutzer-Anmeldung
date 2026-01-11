using System.Net;
using System.Net.Http.Json;
using BergByte.Scratch.UserRegistration.Core.Models;
using BergByte.Scratch.UserRegistration.Core.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace BergByte.Scratch.UserRegistration.Tests;

public class WledServiceTests
{
    private class TestHttpMessageHandler : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, string Content)> CapturedRequests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = request.Content != null ? await request.Content.ReadAsStringAsync(cancellationToken) : string.Empty;
            CapturedRequests.Add((request, content));
            return new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{\"success\":true}")
            };
        }
    }

    [Fact]
    public async Task TriggerAccessGrantedAsync_SendsCorrectPayload()
    {
        // Arrange
        var handler = new TestHttpMessageHandler();
        var httpClient = new HttpClient(handler);
        var config = new WledConfig
        {
            IpAddress = "192.168.1.100",
            SuccessPreset = 2,
            DefaultPreset = 1,
            DurationMs = 10
        };
        var options = Options.Create(config);
        var loggerMock = new MockLogger<WledService>();

        var service = new WledService(httpClient, options, loggerMock);

        // Act
        await service.TriggerAccessGrantedAsync();

        // Assert
        Assert.Equal(2, handler.CapturedRequests.Count);
        
        // First request: SuccessPreset (2)
        var (req1, content1) = handler.CapturedRequests[0];
        Assert.Equal(HttpMethod.Post, req1.Method);
        Assert.Equal("http://192.168.1.100/json/state", req1.RequestUri?.ToString());
        Assert.Equal("{\"ps\":\"2\"}", content1);
        Assert.Equal("application/json", req1.Content?.Headers.ContentType?.MediaType);
        Assert.Null(req1.Content?.Headers.ContentType?.CharSet);
        Assert.Empty(req1.Headers.Accept);

        // Second request: DefaultPreset (1)
        var (req2, content2) = handler.CapturedRequests[1];
        Assert.Equal(HttpMethod.Post, req2.Method);
        Assert.Equal("http://192.168.1.100/json/state", req2.RequestUri?.ToString());
        Assert.Equal("{\"ps\":\"1\"}", content2);
        Assert.Equal("application/json", req2.Content?.Headers.ContentType?.MediaType);
        Assert.Null(req2.Content?.Headers.ContentType?.CharSet);
        Assert.Empty(req2.Headers.Accept);
    }

    private class MockLogger<T> : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) { }
    }
}
