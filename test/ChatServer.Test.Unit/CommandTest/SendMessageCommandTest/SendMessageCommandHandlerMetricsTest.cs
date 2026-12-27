using System.Diagnostics.Metrics;
using ChatServer.Application.Abstractions;
using ChatServer.Application.Contracts.Repositories;
using ChatServer.Application.Contracts.Services;
using ChatServer.Application.Diagnostics;
using ChatServer.Application.Enums;
using ChatServer.Application.Features.Messaging.Commands.Send;
using ChatServer.Application.Features.Messaging.Models;
using ChatServer.Domain.Aggregates;
using ChatServer.Domain.Entities;
using FakeItEasy;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChatServer.Test.Unit.CommandTest.SendMessageCommandTest;

public sealed class SendMessageCommandHandlerMetricsTest : IDisposable
{
    private readonly IClientRepository _fakeClientRepo = A.Fake<IClientRepository>();
    private readonly IMessageSender _fakeSender = A.Fake<IMessageSender>();
    private readonly IUnitOfWork _fakeUow = A.Fake<IUnitOfWork>();
    private readonly SendMessageCommandHandler _sut;

    private readonly MeterListener _listener = new();
    private readonly Dictionary<string, long> _recorded = [];

    public SendMessageCommandHandlerMetricsTest()
    {
        _sut = new SendMessageCommandHandler(_fakeClientRepo, _fakeSender, _fakeUow,
            NullLogger<SendMessageCommandHandler>.Instance);

        A.CallTo(() => _fakeClientRepo.GetByIdAsync(A<Guid>._, A<CancellationToken>._))
            .Returns(new Client(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));

        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == RelayMetrics.MeterName && instrument.Name == RelayMetrics.MessagesInstrumentName)
                listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
        {
            var outcome = (string)tags.ToArray().Single(t => t.Key == "outcome").Value!;
            lock (_recorded)
                _recorded[outcome] = _recorded.GetValueOrDefault(outcome) + value;
        });
        _listener.Start();
    }

    public void Dispose() => _listener.Dispose();

    private static Client OnlineRecipient()
    {
        var client = new Client(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        client.AddConnection(new Connection(Guid.NewGuid().ToString(), client.Id, HubType.Message.ToString()));
        return client;
    }

    private static Client OfflineRecipient() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private void RecipientsResolveTo(params Client?[] recipients) =>
        A.CallTo(() => _fakeClientRepo.GetAsync(A<ISpecification<Client>>._, A<CancellationToken>._))
            .ReturnsNextFromSequence(recipients);

    private static SendMessageCommand Bundle(int size) => new()
    {
        SenderDeviceId = Guid.NewGuid(),
        Bundle = Enumerable.Range(0, size)
            .Select(_ => new IngoingMessage { Id = Guid.NewGuid(), RecipientId = Guid.NewGuid(), Payload = "ciphertext" })
            .ToArray()
    };

    [Fact]
    public async Task Handle_Should_Count_Every_Message_In_The_Bundle_By_Outcome()
    {
        // Arrange
        RecipientsResolveTo(OnlineRecipient(), OnlineRecipient(), OfflineRecipient(), null);

        // Act
        await _sut.Handle(Bundle(4), CancellationToken.None);

        // Assert
        _recorded.Should().BeEquivalentTo(new Dictionary<string, long>
        {
            ["delivered"] = 2,
            ["stored"] = 1,
            ["dropped"] = 1
        });
    }

    [Fact]
    public async Task Handle_When_Save_Fails_Should_Not_Count_Messages_As_Stored()
    {
        // Arrange
        RecipientsResolveTo(OfflineRecipient());
        A.CallTo(() => _fakeUow.SaveChangesAsync(A<CancellationToken>._)).Throws<Exception>();

        // Act
        var result = await _sut.Handle(Bundle(1), CancellationToken.None);

        // Assert
        result.Value.Should().Be(Receipt.Failed);
        _recorded.Should().NotContainKey("stored");
    }
}
