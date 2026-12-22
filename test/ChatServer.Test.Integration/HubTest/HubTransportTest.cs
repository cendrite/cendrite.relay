using System.Text.Json;
using ChatServer.Infrastructure.Persistence.Context;
using ChatServer.Test.Integration.Setup;
using FluentAssertions;

namespace ChatServer.Test.Integration.HubTest;

public class HubTransportTest(IntegrationTestFactory<Program, ChatServerDbContext> factory) : IntegrationTestbase(factory)
{
    [Theory]
    [InlineData("change-eventhub")]
    [InlineData("message-hub")]
    public async Task Negotiate_Should_Offer_WebSockets_Only(string hub)
    {
        var client = CreateClient(Guid.NewGuid().ToString());

        var response = await client.PostAsync($"/{hub}/negotiate?negotiateVersion=1", null);

        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var transports = body.RootElement.GetProperty("availableTransports").EnumerateArray()
            .Select(t => t.GetProperty("transport").GetString())
            .ToList();
        transports.Should().Equal("WebSockets");
    }
}
