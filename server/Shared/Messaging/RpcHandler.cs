using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WfAssist.Shared.Serialization;

namespace WfAssist.Shared.Messaging;

public interface IRpcHandler
{
	public string Method { get; }

	Task<object?> Handle(JsonElement? request);
}

public abstract class RpcHandler<TRequest> : IRpcHandler
{
	public virtual string Method { get; } = typeof(TRequest).Name;

	public abstract Task<object?> Handle(TRequest request);

	Task<object?> IRpcHandler.Handle(JsonElement? request)
	{
		if (request is null && typeof(TRequest).GetProperties(
			    BindingFlags.Public | BindingFlags.Instance).Length != 0)
		{
			throw new ArgumentException(
				$"Request data cannot be empty for method {typeof(TRequest).Name}.");
		}

		var typedRequest = request is null
			? Activator.CreateInstance<TRequest>()
			: request.Value.Deserialize<TRequest>(JsonDefaults.SerializerOptions) ?? throw new ArgumentException(
				$"Failed to deserialize request to {typeof(TRequest).Name}.");

		return Handle(typedRequest);
	}
}

public static class RpcHandlerExtensions
{
	public static void RegisterRpcHandlersFromAssembly(this IServiceCollection services, Assembly assembly)
	{
		services.Scan(scan => scan
			.FromAssemblies(assembly)
			.AddClasses(classes => classes.AssignableTo<IRpcHandler>(), publicOnly: false)
			.As<IRpcHandler>()
			.WithScopedLifetime());
	}
}
