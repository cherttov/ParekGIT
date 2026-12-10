using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using ParekGIT.Data.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Models;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Services
{
	internal sealed class RemoteSyncNotifier : IRemoteSyncNotifier
	{
		private readonly PhotinoWindow _window;
		private readonly IRepositoryStore _repoStore;
		private readonly IGitSyncService _syncService;
		private readonly IGitStatusService _statusService;

		// Constructor
		public RemoteSyncNotifier(PhotinoWindow window, IRepositoryStore repoStore, IGitSyncService syncService, IGitStatusService statusService)
		{
			_window = window;
			_repoStore = repoStore;
			_syncService = syncService;
			_statusService = statusService;
		}

		// Public methods
		public void NotifyCommitsBehind(string repoPath, int commitsBehind, int commitsAhead) =>
			_window.SendIpc("REPO_SYNC_STATUS_CHANGED", new { repoPath, commitsBehind, commitsAhead });

		public async Task NotifySyncStatusAsync(string repoPath)
		{
			int commitsBehind = await _statusService.GetCommitsBehindAsync(repoPath);
			int commitsAhead = await _statusService.GetCommitsAheadAsync(repoPath);
			NotifyCommitsBehind(repoPath, commitsBehind, commitsAhead);
		}

		public async Task RefreshRemoteSyncStatusAsync(string repoPath)
		{
			GitRepository repo = await _repoStore.GetRepositoryAsync(repoPath)
				?? throw new InvalidOperationException($"Repository not found for path: {repoPath}");

			if (!string.IsNullOrEmpty(repo.RemoteUrl))
			{
				await _syncService.FetchRepositoryAsync(repoPath);
				await NotifySyncStatusAsync(repoPath);
			}
		}
	}
}
