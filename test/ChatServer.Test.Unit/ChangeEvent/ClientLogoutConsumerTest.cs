using AutoFixture;
using ChatServer.Application.Abstractions;
using ChatServer.Application.Contracts.Repositories;
using ChatServer.Application.Features.ChangeEvent.Handlers;
using ChatServer.Domain.Aggregates;
using Cendrite.Message.Contracts.Messages.User;
using FakeItEasy;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace ChatServer.Test.Unit.ChangeEvent;

public sealed class ClientLogoutConsumerTest
{
    private readonly Fixture _fixture = new();
    private readonly IClientRepository _fakeClientRepository;
    private readonly IUnitOfWork _fakeUnitOfWork;

    private readonly ClientLogoutConsumer _sut;

    public ClientLogoutConsumerTest()
    {
        _fakeClientRepository = A.Fake<IClientRepository>();
        _fakeUnitOfWork = A.Fake<IUnitOfWork>();
        var fakeLogger = A.Fake<ILogger<ClientLogoutConsumer>>();

        _sut = new ClientLogoutConsumer(_fakeClientRepository, _fakeUnitOfWork, fakeLogger);
    }

    [Fact]
    public async Task Consume_Given_Known_Client_Should_Delete_Client()
    {
        // Arrange
        var client = new Client(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var userLogoutMessage = _fixture.Build<UserLogoutMessage>()
            .With(c => c.DeviceId, client.Id)
            .Create();

        A.CallTo(() => _fakeClientRepository.GetAsync(A<ISpecification<Client>>._, A<CancellationToken>._))
            .Returns(client);

        var fakeConsumeContext = A.Fake<ConsumeContext<UserLogoutMessage>>();
        A.CallTo(() => fakeConsumeContext.Message).Returns(userLogoutMessage);

        // Act
        await _sut.Consume(fakeConsumeContext);

        // Assert
        Assert.NotNull(client.Deleted);
        A.CallTo(() => _fakeUnitOfWork.SaveChangesAsync(A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }
}
