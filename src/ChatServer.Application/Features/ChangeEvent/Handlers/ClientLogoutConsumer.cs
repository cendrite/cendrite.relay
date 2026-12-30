using ChatServer.Application.Contracts.Repositories;
using ChatServer.Application.Specifications.Client;
using Cendrite.Message.Contracts.Messages.User;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace ChatServer.Application.Features.ChangeEvent.Handlers;

public sealed class ClientLogoutConsumer(
    IClientRepository clientRepository,
    IUnitOfWork unitOfWork,
    ILogger<ClientLogoutConsumer> logger)
    : IConsumer<UserLogoutMessage>
{
    public async Task Consume(ConsumeContext<UserLogoutMessage> context)
    {
        try
        {
            var loggedOutClient = await clientRepository.GetAsync(new ClientByIdSpec(context.Message.DeviceId), context.CancellationToken);

            if (loggedOutClient is null)
                logger.LogWarning("No client found for device id: {DeviceId}", context.Message.DeviceId);
            else
                loggedOutClient.SetDelete();

            await unitOfWork.SaveChangesAsync(context.CancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error consuming UserLogoutMessage: {Message}", context.Message);
            throw;
        }
    }
}
