using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Data.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchRenameHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitBranchService _branchService;
		private readonly ITodoStore _todoStore;

		public string Action => "BRANCH_RENAME";

		// Constructor
		public BranchRenameHandler(PhotinoWindow window, IGitBranchService branchService, ITodoStore todoStore)
		{
			_window = window;
			_branchService = branchService;
			_todoStore = todoStore;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string oldName = payload.GetRequiredString("oldName");
			string newName = payload.GetRequiredString("newName");

			await _branchService.RenameBranchAsync(repoPath, oldName, newName);
			await _todoStore.RenameBranchTodosAsync(repoPath, oldName, newName);

			// Response
			_window.SendIpc("BRANCH_RENAMED", new
			{
				repoPath,
				oldName,
				newName
			});
		}
	}
}
