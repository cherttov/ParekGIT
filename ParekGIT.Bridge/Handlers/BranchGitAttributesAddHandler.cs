using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchGitAttributesAddHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly ITemplateService _templateService;

		public string Action => "BRANCH_GITATTRIBUTES_ADD";

		// Constructor
		public BranchGitAttributesAddHandler(PhotinoWindow window, ITemplateService templateService)
		{
			_window = window;
			_templateService = templateService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string gitAttributes = payload.GetRequiredString("gitAttributes");
			string eol = payload.GetOptionalString("eol", "lf");
			string customRules = payload.GetOptionalString("customRules");

			await _templateService.WriteGitAttributesAsync(repoPath, gitAttributes, eol, customRules);
			BranchFilesInfo branchFiles = _templateService.GetBranchFilesInfo(repoPath);

			_window.SendIpc("BRANCH_GITATTRIBUTES_ADDED", new { branchFiles });
		}
	}
}
