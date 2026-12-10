using ParekGIT.Bridge.Interfaces;
using ParekGIT.Core.Models;
using ParekGIT.Data.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Core.Helpers;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class RepoCloneHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IRepositoryStore _repoStore;
		private readonly IGitRepositoryService _repoService;

		public string Action => "REPO_CLONE";

		// Constructor
		public RepoCloneHandler(PhotinoWindow window, IRepositoryStore repoStore, IGitRepositoryService repoService)
		{
			_window = window;
			_repoStore = repoStore;
			_repoService = repoService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoUrl = payload.GetRequiredString("repoUrl");
			bool asLocal = payload.GetOptionalBool("asLocal");
			string parentPath = payload.GetRequiredString("localPath");

			// Get repo name & combine with passed path
			string repoName = Path.GetFileNameWithoutExtension(repoUrl.TrimEnd('/').Split('/').Last());
			string localPath = PathHelper.Normalize(Path.Combine(parentPath, repoName));

			await _repoService.CloneRepositoryAsync(repoUrl, asLocal, localPath);

			var repo = new GitRepository
			{
				Id = Guid.NewGuid(),
				Name = repoName,
				AbsolutePath = localPath,
				LastAccessed = DateTime.UtcNow,
				RemoteUrl = asLocal ? null : repoUrl
			};

			await _repoStore.UpsertRepositoryAsync(repo);

			// Response
			_window.SendIpc("REPO_CLONED", new { repo });
		}
	}
}
