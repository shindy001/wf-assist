using System.Text.Json;

namespace WfAssist.Shared.Messaging;


public record Request
{
	public required string Method { get; init; }
	public JsonElement? Data { get; init; }
}
