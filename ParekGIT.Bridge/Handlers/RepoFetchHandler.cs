using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class RepoFetchHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitSyncService _syncService;
		private readonly IRemoteSyncNotifier _syncNotifier;

		public string Action => "REPO_FETCH";

		// Constructor
		public RepoFetchHandler(PhotinoWindow window, IGitSyncService syncService, IRemoteSyncNotifier syncNotifier)
		{
			_window = window;
			_syncService = syncService;
			_syncNotifier = syncNotifier;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");

			await _syncService.FetchRepositoryAsync(repoPath);
			await _syncNotifier.NotifySyncStatusAsync(repoPath);

			// Response
			_window.SendIpc("REPO_FETCHED", new { success = true });
		}
	}
}
