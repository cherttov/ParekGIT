using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchPublishHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitSyncService _syncService;

		public string Action => "BRANCH_PUBLISH";
		
		// Constructor
		public BranchPublishHandler(PhotinoWindow window, IGitSyncService syncService)
		{
			_window = window;
			_syncService = syncService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");

			// branchName not required as "IGitSyncService.PushAsync()" always targets currently checked out branch
			await _syncService.PushAsync(repoPath);

			// Response
			_window.SendIpc("BRANCH_PUBLISHED", new { success = true });
		}
	}
}
