using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchHistoryLoadHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitHistoryService _historyService;

		public string Action => "BRANCH_HISTORY_LOAD";

		// Constructor
		public BranchHistoryLoadHandler(PhotinoWindow window, IGitHistoryService historyService)
		{
			_window = window;
			_historyService = historyService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string branchName = payload.GetRequiredString("branchName");
			int skip = payload.GetOptionalInt("skip", 0);
			int take = payload.GetOptionalInt("take", 50);

			IEnumerable<GitCommit> commits = await _historyService.GetBranchHistoryAsync(repoPath, branchName, skip, take);

			// Response
			_window.SendIpc(skip > 0 ? "BRANCH_HISTORY_APPENDED" : "BRANCH_HISTORY_LOADED", new { commits });
		}
	}
}
