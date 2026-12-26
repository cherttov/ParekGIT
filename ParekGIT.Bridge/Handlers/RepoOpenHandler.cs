using ParekGIT.Bridge.Interfaces;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Core.Helpers;
using ParekGIT.Data.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class RepoOpenHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IRepositoryStore _repoStore;
		private readonly ISettingsStore _settingsStore;
		private readonly IGitBranchService _branchService;
		private readonly IRepositoryWatcher _repoWatcher;
		private readonly IFileSystemService _fileSystem;
		private readonly ITemplateService _templateService;

		public string Action => "REPO_OPEN";

		// Constructor
		public RepoOpenHandler(PhotinoWindow window, IRepositoryStore repoStore, ISettingsStore settingsStore,
			IGitBranchService branchService, IRepositoryWatcher repoWatcher, IFileSystemService fileSystem, ITemplateService templateService)
		{
			_window = window;
			_repoStore = repoStore;
			_settingsStore = settingsStore;
			_branchService = branchService;
			_repoWatcher = repoWatcher;
			_fileSystem = fileSystem;
			_templateService = templateService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");

			var repo = await _repoStore.GetRepositoryAsync(repoPath);

			// Failed response
			if (!_fileSystem.DirectoryExists(repoPath) || repo == null)
			{
				await _repoStore.UpdateRepositoryValidStateAsync(repoPath, isValid: false);
				_repoWatcher.StopWatching();

				// Make an IPC message that path is missing to resolve
				_window.SendIpc("REPO_PATH_MISSING", new { repoPath });
				return;
			}

			// Update last accessed timestamp
			await _repoStore.TouchRepositoryAsync(repoPath);

			// Get branches
			IEnumerable<GitBranch> branches = await _branchService.GetBranchesAsync(repoPath);
			GitBranch branch = branches.FirstOrDefault(b => b.IsCurrent == true)!;
			_repoWatcher.WatchRepository(repoPath);

			// Update last repo path
			await _settingsStore.UpdateUserSettingsAsync(settings =>
			{
				if (PathHelper.AreEqual(settings.LastRepoPath, repoPath))
					return false;

				settings.LastRepoPath = repoPath;
				return true;
			});

			// Get files info (hasLicense, hasGitignore, hasAttributes)
			BranchFilesInfo branchFiles = _templateService.GetBranchFilesInfo(repoPath);

			// Response
			_window.SendIpc("REPO_OPENED", new { repo, branch, branches, branchFiles });
		}
	}
}
