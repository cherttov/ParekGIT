using ParekGIT.Bridge.Interfaces;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class CommitDetailsLoadHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitHistoryService _historyService;

		public string Action => "COMMIT_DETAILS_LOAD";

		// Constructor
		public CommitDetailsLoadHandler(PhotinoWindow window, IGitHistoryService historyService)
		{
			_window = window;
			_historyService = historyService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string commitHash = payload.GetRequiredString("commitHash");

			CommitDetailsResult details = await _historyService.GetCommitDetailsAsync(repoPath, commitHash);

			// Response
			_window.SendIpc("COMMIT_DETAILS_LOADED", new
			{
				author = details.Author,
				message = details.Message,
				files = details.Files
			});
		}
	}
}
