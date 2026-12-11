using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using RouteFlow.Application.Abstractions.Routing;
using RouteFlow.Infrastructure.Routing.Osrm;

namespace RouteFlow.Optimization.Tests;

public class OsrmTests
{
    private static readonly Coordinate[] Points = [new(55, 37), new(56, 38)];

    private class Reply(string json, HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("/table/v1/driving/37,55;38,56?annotations=duration,distance", request.RequestUri!.PathAndQuery);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }

    private static OsrmMatrixProvider Provider(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(new HttpClient(new Reply(json,status)) { BaseAddress = new Uri("http://osrm.test") },
            Options.Create(new OsrmSettings { MaxCoordinates = 2 }));

    private sealed class NetworkFailure(bool timeout) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromException<HttpResponseMessage>(timeout ? new TaskCanceledException() : new HttpRequestException());
    }

    [Fact]
    public async Task DistinguishesTimeoutTransportFailureAndCallerCancellation()
    {
        OsrmMatrixProvider Create(bool timeout) =>
            new(new HttpClient(new NetworkFailure(timeout)) { BaseAddress = new Uri("http://osrm.test") },
                Options.Create(new OsrmSettings { MaxCoordinates = 2 }));
        await Assert.ThrowsAsync<TimeoutException>(() => Create(true).GetDistanceMatrixAsync(Points));
        await Assert.ThrowsAsync<HttpRequestException>(() => Create(false).GetDistanceMatrixAsync(Points));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Create(true).GetDistanceMatrixAsync(Points, new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task RoundsUpAndPreservesDirection()
    {
        var result = await Provider("""{"code":"Ok","distances":[[0,3.2],[8,0]],"durations":[[0,4.1],[9,0]]}""")
            .GetDistanceMatrixAsync(Points);
        Assert.Equal(4,result.DistanceMatrix[0][1]);
        Assert.Equal(8,result.DistanceMatrix[1][0]);
        Assert.Equal(5,result.TimeMatrix[0][1]);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("[[0],[1,0]]")]
    [InlineData("[[0,null],[1,0]]")]
    [InlineData("[[0,-1],[1,0]]")]
    [InlineData("[[0,2147483648],[1,0]]")]
    [InlineData("[[0,1e400],[1,0]]")]
    [InlineData("[[0,NaN],[1,0]]")]
    public async Task RejectsInvalidMatrix(string matrix)
    {
        var json = $$"""{"code":"Ok","distances":{{matrix}},"durations":[[0,1],[1,0]]}""";
        await Assert.ThrowsAsync<InvalidDataException>(() => Provider(json).GetDistanceMatrixAsync(Points));
    }

    [Fact]
    public async Task RejectsUnsuccessfulHttpAndOsrmCodes()
    {
        await Assert.ThrowsAsync<HttpRequestException>(() => Provider("{}", HttpStatusCode.BadGateway).GetDistanceMatrixAsync(Points));
        await Assert.ThrowsAsync<InvalidDataException>(() => Provider("""{"code":"NoTable"}""").GetDistanceMatrixAsync(Points));
    }
}
