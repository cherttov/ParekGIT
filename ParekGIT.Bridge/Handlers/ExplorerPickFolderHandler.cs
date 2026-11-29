using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ExplorerPickFolderHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;

		public string Action => "EXPLORER_FOLDER_PICK";

		// Constructor
		public ExplorerPickFolderHandler(PhotinoWindow window)
		{
			_window = window;
		}

		public Task ExecuteAsync(JsonElement payload)
		{
			string[] selectedDir = _window.ShowOpenFolder(multiSelect: false);

			if (selectedDir != null && selectedDir.Length > 0)
			{
				// Response (success)
				_window.SendIpc("EXPLORER_FOLDER_PICKED", new { path = selectedDir[0] });
			}
			else
			{
				// Response (cancel)
				_window.SendIpc("EXPLORER_FOLDER_CANCELED", new { });
			}
			return Task.CompletedTask;
		}
	}
}
