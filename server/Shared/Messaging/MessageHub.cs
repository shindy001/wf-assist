using Microsoft.AspNetCore.SignalR;

namespace WfAssist.Shared.Messaging;

/// <summary>
/// Shared hub for messages sent via SignalR.
/// </summary>
public sealed class MessageHub : Hub
{
	private readonly IEnumerable<IRpcHandler> _handlers;

	public MessageHub(IEnumerable<IRpcHandler> handlers)
	{
		_handlers = handlers;
	}

	public async Task<object?> ReceiveMessage(Request request)
	{
		var handler = _handlers.FirstOrDefault(x => x.Method == request.Method);
		if (handler is null)
		{
			throw new HubException($"No handler found for {request.Method}, make sure handler for this request is registered.");
		}

		return await handler.Handle(request.Data);
	}
}

