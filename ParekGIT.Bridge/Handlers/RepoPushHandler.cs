using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class RepoPushHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitSyncService _syncService;

		public string Action => "REPO_PUSH";

		// Constructor
		public RepoPushHandler(PhotinoWindow window, IGitSyncService syncService)
		{
			_window = window;
			_syncService = syncService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");

			await _syncService.PushAsync(repoPath);

			// Response
			_window.SendIpc("REPO_PUSHED", new { success = true });
		}
	}
}
