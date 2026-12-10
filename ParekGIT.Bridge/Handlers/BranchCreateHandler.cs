using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchCreateHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitBranchService _branchService;
		private readonly ITemplateService _templateService;

		public string Action => "BRANCH_CREATE";

		// Constructor
		public BranchCreateHandler(PhotinoWindow window, IGitBranchService branchService, ITemplateService templateService)
		{
			_window = window;
			_branchService = branchService;
			_templateService = templateService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string branchName = payload.GetRequiredString("branchName");

			// Create new branch (with checkout)
			await _branchService.CreateBranchAsync(repoPath, branchName);

			// Update displayed list
			IEnumerable<GitBranch> branches = await _branchService.GetBranchesAsync(repoPath);
			GitBranch branch = branches.FirstOrDefault(b => b.IsCurrent == true)!;
			BranchFilesInfo branchFiles = _templateService.GetBranchFilesInfo(repoPath);

			// Response
			_window.SendIpc("BRANCH_CHECKED_OUT", new { branch, branches, branchFiles });
		}
	}
}
