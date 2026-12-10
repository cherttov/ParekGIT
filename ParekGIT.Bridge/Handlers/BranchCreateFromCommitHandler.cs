using ParekGIT.Bridge.Interfaces;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchCreateFromCommitHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitBranchService _branchService;

		public string Action => "BRANCH_CREATE_FROM_COMMIT";

		// Constructor
		public BranchCreateFromCommitHandler(PhotinoWindow window, IGitBranchService branchService)
		{
			_window = window;
			_branchService = branchService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string branchName = payload.GetRequiredString("branchName");
			string commitHash = payload.GetRequiredString("commitHash");

			// Create new branch (with checkout)
			await _branchService.CreateBranchFromCommitAsync(repoPath, branchName, commitHash);

			// Update displayed list
			IEnumerable<GitBranch> branches = await _branchService.GetBranchesAsync(repoPath);
			GitBranch branch = branches.FirstOrDefault(b => b.IsCurrent == true)!;

			// Response
			_window.SendIpc("BRANCH_CHECKED_OUT", new { branch, branches });
		}
	}
}
