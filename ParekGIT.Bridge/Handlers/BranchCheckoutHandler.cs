using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchCheckoutHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitBranchService _branchService;
		private readonly IGitStashService _stashService;
		private readonly ITemplateService _templateService;

		public string Action => "BRANCH_CHECKOUT";

		// Constructor
		public BranchCheckoutHandler(PhotinoWindow window, IGitBranchService branchService, IGitStashService stashService, ITemplateService templateService)
		{
			_window = window;
			_branchService = branchService;
			_stashService = stashService;
			_templateService = templateService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string branchName = payload.GetRequiredString("branchName");
			bool isRemote = payload.GetOptionalBool("isRemote");
			bool stashChanges = payload.GetOptionalBool("stashChanges");

			// Stash all changes
			if (stashChanges)
				await _stashService.StashSaveAsync(repoPath, string.Empty, []);

			// Change branch in git
			await _branchService.CheckoutBranchAsync(repoPath, branchName, isRemote);

			// Update displayed list
			IEnumerable<GitBranch> branches = await _branchService.GetBranchesAsync(repoPath);
			GitBranch branch = branches.FirstOrDefault(b => b.IsCurrent == true)!;
			BranchFilesInfo branchFiles = _templateService.GetBranchFilesInfo(repoPath);

			// Response
			_window.SendIpc("BRANCH_CHECKED_OUT", new { branch, branches, branchFiles });
		}
	}
}
