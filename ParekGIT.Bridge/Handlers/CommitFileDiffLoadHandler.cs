using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class CommitFileDiffLoadHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitStatusService _statusService;

		public string Action => "COMMIT_FILE_DIFF_LOAD";

		// Constructor
		public CommitFileDiffLoadHandler(PhotinoWindow window, IGitStatusService statusService)
		{
			_window = window;
			_statusService = statusService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string commitHash = payload.GetRequiredString("commitHash");
			string filePath = payload.GetRequiredString("filePath");

			var diffText = await _statusService.GetHistoryFileDiffAsync(repoPath, commitHash, filePath);

			// Response
			_window.SendIpc("COMMIT_FILE_DIFF_LOADED", new { diffText });
		}
	}
}
