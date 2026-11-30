namespace WfAssist.Shared.Messaging;

/// <summary>
/// Abstract notification used as base for WfAssist app notification. Notification are sent via <see cref="INotificationSender"/>
/// </summary>
public abstract record Notification;