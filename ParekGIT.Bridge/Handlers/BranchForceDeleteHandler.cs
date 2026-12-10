using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Data.Interfaces;
using Photino.NET;
using System.Text.Json;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchForceDeleteHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitBranchService _branchService;
		private readonly ITodoStore _todoStore;

		public string Action => "BRANCH_FORCE_DELETE";

		// Constructor
		public BranchForceDeleteHandler(PhotinoWindow window, IGitBranchService branchService, ITodoStore todoStore)
		{
			_window = window;
			_branchService = branchService;
			_todoStore = todoStore;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string branchName = payload.GetRequiredString("branchName");

			await _branchService.ForceDeleteBranchAsync(repoPath, branchName);
			await _todoStore.DeleteBranchTodosAsync(repoPath, branchName);

			// Response
			_window.SendIpc("BRANCH_DELETED", new { repoPath, branchName });
		}
	}
}
