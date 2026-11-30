using Microsoft.AspNetCore.SignalR;

namespace WfAssist.Shared.Messaging;

public interface INotificationSender
{
	Task Send(Notification message);
}

internal sealed class NotificationSender(IHubContext<MessageHub> messageHub) : INotificationSender
{
	public async Task Send(Notification message)
	{
		await messageHub.Clients.All.SendAsync(message.GetType().Name, message);
	}
}
