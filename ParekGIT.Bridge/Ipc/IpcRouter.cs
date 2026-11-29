using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc.Models;
using ParekGIT.Core.Interfaces;
using Photino.NET;
using System.Text.Json;

namespace ParekGIT.Bridge.Ipc
{
	internal sealed class IpcRouter : IIpcRouter
	{
		private readonly Dictionary<string, IMessageHandler> _handlers = new();
		private readonly ILogger _logger;

		// Constructor
		public IpcRouter(ILogger logger)
		{
			_logger = logger;
		}

		public void RegisterHandler(IMessageHandler handler)
		{
			if (!_handlers.TryAdd(handler.Action, handler))
				throw new InvalidOperationException($"Duplicate IPC handler registered for action '{handler.Action}'.");
		}

		public async void HandleMessage(object? sender, WebMessageReceivedEventArgs e)
		{
			if (sender is not PhotinoWindow window) return;
			string message = e.Message;

			try
			{
				var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
				var ipcMessage = JsonSerializer.Deserialize<IpcMessage>(message, options);

				if (ipcMessage == null) return;

				if (_handlers.TryGetValue(ipcMessage.Action, out var handler))
				{
					await handler.ExecuteAsync(ipcMessage.Payload);
				}
				else
				{
					string warning = $"No handler found for action: {ipcMessage.Action}";
					await _logger.LogWarningAsync(warning);
					Console.WriteLine(warning);

					window.SendIpcError(warning);
				}
			}
			catch (Exception ex)
			{
				await _logger.LogErrorAsync("Failed to process IPC Message", ex);
				Console.WriteLine($"Failed to process IPC Message: {ex.Message}");
				window.SendIpcError(ex.Message);
			}
		}
	}
}
