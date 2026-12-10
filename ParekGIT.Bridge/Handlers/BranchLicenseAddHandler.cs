using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Helpers;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Core.Models;
using ParekGIT.Data.Interfaces;
using Photino.NET;
using System.Text.Json;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchLicenseAddHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly ITemplateService _templateService;
		private readonly IGitConfigService _configService;
		private readonly IRepositoryStore _repoStore;

		public string Action => "BRANCH_LICENSE_ADD";

		// Constructor
		public BranchLicenseAddHandler(PhotinoWindow window, ITemplateService templateService, IGitConfigService configService, IRepositoryStore repoStore)
		{
			_window = window;
			_templateService = templateService;
			_configService = configService;
			_repoStore = repoStore;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string license = payload.GetRequiredString("license");
			string year = payload.GetOptionalString("licenseYear");
			string organization = payload.GetOptionalString("licenseOrganization");
			string project = payload.GetOptionalString("licenseProject");

			if (string.IsNullOrWhiteSpace(year))
				year = DateTime.Now.Year.ToString();

			if (string.IsNullOrWhiteSpace(organization))
			{
				GitConfigInfo localConfig = await _configService.GetLocalConfigAsync(repoPath);
				organization = localConfig.Name;
				if (string.IsNullOrWhiteSpace(organization))
				{
					GitConfigInfo globalConfig = await _configService.GetGlobalConfigAsync(null);
					organization = globalConfig.Name;
				}
			}

			if (string.IsNullOrWhiteSpace(project))
			{
				GitRepository? repo = await _repoStore.GetRepositoryAsync(repoPath);
				project = !string.IsNullOrWhiteSpace(repo?.Name)
					? repo.Name
					: Path.GetFileName(PathHelper.Normalize(repoPath));
			}

			await _templateService.WriteLicenseAsync(repoPath, license, year, organization, project);
			BranchFilesInfo branchFiles = _templateService.GetBranchFilesInfo(repoPath);

			_window.SendIpc("BRANCH_LICENSE_ADDED", new { branchFiles });
		}
	}
}
