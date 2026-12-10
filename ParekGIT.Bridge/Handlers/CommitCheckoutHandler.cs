using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class CommitCheckoutHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitHistoryService _historyService;

		public string Action => "COMMIT_CHECKOUT";

		// Constructor
		public CommitCheckoutHandler(PhotinoWindow window, IGitHistoryService historyService)
		{
			_window = window;
			_historyService = historyService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string commitHash = payload.GetRequiredString("commitHash");

			await _historyService.CheckoutCommitAsync(repoPath, commitHash);

			// Response
			_window.SendIpc("COMMIT_CHECKED_OUT", new { success = true });
		}
	}
}
