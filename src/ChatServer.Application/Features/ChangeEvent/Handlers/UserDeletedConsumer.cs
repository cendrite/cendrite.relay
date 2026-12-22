using ChatServer.Application.Contracts.Repositories;
using ChatServer.Application.Contracts.Services;
using ChatServer.Application.Features.ChangeEvent.Base;
using ChatServer.Application.Features.ChangeEvent.Payloads;
using ChatServer.Application.Enums;
using Cendrite.Message.Contracts.Messages.User;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace ChatServer.Application.Features.ChangeEvent.Handlers;

public sealed class UserDeletedConsumer(
    IChangeEventNotifier notifier,
    IClientRepository clientRepository,
    IUnitOfWork unitOfWork,
    ILogger<UserDeletedConsumer> logger)
    : IConsumer<UserDeletedMessage>
{
    public async Task Consume(ConsumeContext<UserDeletedMessage> ctx)
    {
        var ct = ctx.CancellationToken;

        try
        {
            var clients = await clientRepository.GetByUserIdAsync(ctx.Message.UserId, ct);

            foreach (var client in clients)
            {
                if (client.GetConnection(HubType.ChangeEvent.ToString()) is { } connection)
                {
                    await notifier.NotifyAsync(connection.TransientId, new Base.ChangeEvent(
                        Guid.NewGuid(),
                        ChangeEventType.Deleted,
                        "ClientDeleted",
                        "Client deleted",
                        new ClientDeletedEvent(client.ConnectionId)), ct);
                }
                clientRepository.Delete(client);
            }

            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error consuming UserDeletedMessage: {Message}", ctx.Message);
            throw;
        }
    }
}
