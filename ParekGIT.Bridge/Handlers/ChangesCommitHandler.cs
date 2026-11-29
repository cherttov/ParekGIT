using ParekGIT.Bridge.Interfaces;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Models;
using ParekGIT.Data.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ChangesCommitHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IRepositoryStore _repoStore;
		private readonly IGitWorkingTreeService _workingTreeService;
		private readonly IGitSyncService _syncService;
		private readonly IGitStatusService _statusService;
		private readonly IRemoteSyncNotifier _syncNotifier;

		public string Action => "CHANGES_COMMIT";

		// Constructor
		public ChangesCommitHandler(PhotinoWindow window, IRepositoryStore repoStore, IGitWorkingTreeService workingTreeService,
			IGitSyncService syncService, IGitStatusService statusService, IRemoteSyncNotifier syncNotifier)
		{
			_window = window;
			_workingTreeService = workingTreeService;
			_syncService = syncService;
			_statusService = statusService;
			_repoStore = repoStore;
			_syncNotifier = syncNotifier;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string message = payload.GetRequiredString("message");
			string description = payload.GetOptionalString("description");
			List<string> files = payload.GetRequiredStringList("files", false);

			string message = payload.GetProperty("message").GetString()
				?? throw new IpcPayloadException("message");

			string description = payload.TryGetProperty("description", out var descriptionProperty)
				? (descriptionProperty.GetString() ?? "")
				: "";

			var files = new List<string>();
			foreach (var file in payload.GetProperty("files").EnumerateArray())
				files.Add(file.GetString() ?? "");
			if (files.Count == 0) throw new IpcPayloadException("files", "must contain at least 1 file");

			// Commit locally
			await _workingTreeService.CommitAsync(repoPath, message, description, files);

			// Refresh remote sync status
			GitRepository repo = await _repoStore.GetRepositoryAsync(repoPath)
				?? throw new InvalidOperationException($"Repository not found for path: {repoPath}");

			if (!string.IsNullOrEmpty(repo.RemoteUrl))
			{
				await _syncService.FetchRepositoryAsync(repoPath);

				int commitsBehind = await _statusService.GetCommitsBehindAsync(repoPath);
				int commitsAhead = await _statusService.GetCommitsAheadAsync(repoPath);
				_syncNotifier.NotifyCommitsBehind(repoPath, commitsBehind, commitsAhead);
			}

			// Response
			_window.SendIpc("CHANGES_COMMITTED", new { success = true });
		}
	}
}
