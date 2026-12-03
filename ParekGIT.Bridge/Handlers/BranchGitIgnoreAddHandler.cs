using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchGitIgnoreAddHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly ITemplateService _templateService;

		public string Action => "BRANCH_GITIGNORE_ADD";

		// Constructor
		public BranchGitIgnoreAddHandler(PhotinoWindow window, ITemplateService templateService)
		{
			_window = window;
			_templateService = templateService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string gitIgnore = payload.GetRequiredString("gitIgnore");

			await _templateService.WriteGitIgnoreAsync(repoPath, gitIgnore);
			BranchFilesInfo branchFiles = _templateService.GetBranchFilesInfo(repoPath);

			_window.SendIpc("BRANCH_GITIGNORE_ADDED", new { branchFiles });
		}
	}
}
