using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Json;

namespace WfAssist.Shared.Serialization;

public static class JsonDefaults
{
	public static JsonOptions Configure(JsonOptions options)
	{
		options.SerializerOptions.AllowOutOfOrderMetadataProperties = true;
		options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
		options.SerializerOptions.PropertyNameCaseInsensitive = true;
		options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
		options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;

		if (!options.SerializerOptions.Converters
			    .OfType<JsonStringEnumConverter>().Any())
		{
			options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
		}

		return options;
	}

	public static JsonSerializerOptions SerializerOptions { get; } =
		Configure(new JsonOptions()).SerializerOptions;
}