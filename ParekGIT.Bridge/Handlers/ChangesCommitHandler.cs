using ParekGIT.Bridge.Interfaces;
using ParekGIT.Data.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ChangesCommitHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitWorkingTreeService _workingTreeService;
		private readonly IRemoteSyncNotifier _syncNotifier;

		public string Action => "CHANGES_COMMIT";

		// Constructor
		public ChangesCommitHandler(PhotinoWindow window, IGitWorkingTreeService workingTreeService, IRemoteSyncNotifier syncNotifier)
		{
			_window = window;
			_workingTreeService = workingTreeService;
			_syncNotifier = syncNotifier;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string message = payload.GetRequiredString("message");
			string description = payload.GetOptionalString("description");
			List<string> files = payload.GetRequiredStringList("files", allowEmpty: false);

			await _workingTreeService.CommitAsync(repoPath, message, description, files);
			await _syncNotifier.RefreshRemoteSyncStatusAsync(repoPath);

			// Response
			_window.SendIpc("CHANGES_COMMITTED", new { success = true });
		}
	}
}
