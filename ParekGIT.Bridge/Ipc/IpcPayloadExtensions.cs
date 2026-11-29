using ParekGIT.Bridge.Ipc.Models;
using System.Text.Json;

namespace ParekGIT.Bridge.Ipc
{
	internal static class IpcPayloadExtensions
	{
		// String
		public static string GetRequiredString(this JsonElement payload, string propertyName)
		{
			if (!payload.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.String)
				throw new IpcPayloadException(propertyName);

			return property.GetString() ?? throw new IpcPayloadException(propertyName);
		}

		public static string GetOptionalString(this JsonElement payload, string propertyName, string defaultValue = "")
		{
			if (!payload.TryGetProperty(propertyName, out var property) || property.ValueKind == JsonValueKind.Null)
				return defaultValue;

			if (property.ValueKind != JsonValueKind.String)
				throw new IpcPayloadException(propertyName);

			return property.GetString() ?? defaultValue;
		}

		// Bool
		public static bool GetRequiredBool(this JsonElement payload, string propertyName)
		{
			if (!payload.TryGetProperty(propertyName, out var property) || property.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
				throw new IpcPayloadException(propertyName);

			return property.GetBoolean();
		}

		public static bool GetOptionalBool(this JsonElement payload, string propertyName, bool defaultValue = false)
		{
			if (!payload.TryGetProperty(propertyName, out var property) || property.ValueKind == JsonValueKind.Null)
				return defaultValue;

			if (property.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
				throw new IpcPayloadException(propertyName);

			return property.GetBoolean();
		}

		// Integer
		public static int GetRequiredInt(this JsonElement payload, string propertyName)
		{
			if (!payload.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.Number || !property.TryGetInt32(out int value))
				throw new IpcPayloadException(propertyName);

			return value;
		}

		public static int GetOptionalInt(this JsonElement payload, string propertyName, int defaultValue = 0)
		{
			if (!payload.TryGetProperty(propertyName, out var property) || property.ValueKind == JsonValueKind.Null)
				return defaultValue;

			if (property.ValueKind != JsonValueKind.Number || !property.TryGetInt32(out int value))
				throw new IpcPayloadException(propertyName);

			return value;
		}

		// String list
		public static List<string> GetRequiredStringList(this JsonElement payload, string propertyName, bool allowEmpty = true)
		{
			if (!payload.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.Array)
				throw new IpcPayloadException(propertyName);

			var items = new List<string>();
			foreach (var item in property.EnumerateArray())
			{
				if (item.ValueKind != JsonValueKind.String)
					throw new IpcPayloadException(propertyName);

				string? value = item.GetString();
				if (!string.IsNullOrEmpty(value))
					items.Add(value);
			}

			if (!allowEmpty && items.Count == 0)
				throw new IpcPayloadException(propertyName);

			return items;
		}

		// Any
		public static JsonElement GetRequiredProperty(this JsonElement payload, string propertyName)
		{
			if (!payload.TryGetProperty(propertyName, out var property) || property.ValueKind == JsonValueKind.Null)
				throw new IpcPayloadException(propertyName);

			return property;
		}
	}
}
