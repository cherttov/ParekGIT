using ParekGIT.Bridge.Interfaces;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchListLoadHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitBranchService _branchService;

		public string Action => "BRANCH_LIST_LOAD";

		// Constructor
		public BranchListLoadHandler(PhotinoWindow window, IGitBranchService branchService)
		{
			_window = window;
			_branchService = branchService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");

			IEnumerable<GitBranch> branches = await _branchService.GetBranchesAsync(repoPath);

			// Response
			_window.SendIpc("BRANCH_LIST_LOADED", new { branches });
		}
	}
}
