using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace WfAssist.Shared.Messaging;

/// <summary>
/// Registers WebSocket messaging middleware, both <see cref="AddMessaging"/> and <see cref="UseMessaging"/> needs to be called for messaging to work.
/// </summary>
public static class MessagingExtensions
{
	/// <summary>
	/// Registers messaging services and handlers.
	/// </summary>
	/// <param name="services"></param>
	public static void AddMessaging(this IServiceCollection services)
	{
		services.AddSignalR(opt => opt.EnableDetailedErrors = true);
		services.AddTransient<INotificationSender, NotificationSender>();
	}

	/// <summary>
	/// Maps WebSocket route and RPCs.
	/// </summary>
	/// <param name="app"></param>
	/// <param name="websocketRoute"></param>
	public static void UseMessaging(this WebApplication app, string websocketRoute = Constants.ApiWebSocketRoute)
	{
		app.MapHub<MessageHub>(websocketRoute);
	}
}