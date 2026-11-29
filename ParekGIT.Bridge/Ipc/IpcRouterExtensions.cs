using ParekGIT.Bridge.Ipc.Models;
using Photino.NET;
using System.Text.Json;

namespace ParekGIT.Bridge.Ipc
{
	internal static class IpcRouterExtensions
	{
		public static void SendIpc<T>(this PhotinoWindow window, string action, T payload)
		{
			var message = IpcMessage.Create(action, payload);
			window.SendWebMessage(JsonSerializer.Serialize(message));
		}

		public static void SendIpcError(this PhotinoWindow window, string message) =>
			window.SendIpc("APP_ERROR", new { message });
	}
}
