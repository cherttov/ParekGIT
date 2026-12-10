using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class CommitRevertHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitHistoryService _historyService;
		private readonly IRemoteSyncNotifier _syncNotifier;

		public string Action => "COMMIT_REVERT";

		// Constructor
		public CommitRevertHandler(PhotinoWindow window, IGitHistoryService historyService, IRemoteSyncNotifier syncNotifier)
		{
			_window = window;
			_historyService = historyService;
			_syncNotifier = syncNotifier;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string commitHash = payload.GetRequiredString("commitHash");

			await _historyService.RevertCommitAsync(repoPath, commitHash);
			await _syncNotifier.RefreshRemoteSyncStatusAsync(repoPath);

			// Response
			_window.SendIpc("COMMIT_REVERTED", new { success = true });
		}
	}
}
