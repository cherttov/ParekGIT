using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchMergeHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitBranchService _branchService;

		public string Action => "BRANCH_MERGE";

		// Constructor
		public BranchMergeHandler(PhotinoWindow window, IGitBranchService branchService)
		{
			_window = window;
			_branchService = branchService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string sourceBranch = payload.GetRequiredString("sourceBranch");
			string targetBranch = payload.GetRequiredString("targetBranch");

			await _branchService.MergeBranchesAsync(repoPath, sourceBranch, targetBranch);

			// Response
			_window.SendIpc("BRANCH_MERGED", new { success = true });
		}
	}
}
