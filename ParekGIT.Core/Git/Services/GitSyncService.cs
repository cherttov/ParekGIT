using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Core.Git.Services
{
	internal sealed class GitSyncService : IGitSyncService
	{
		private readonly IGitCommandExecutor _executor;

		// Constructor
		public GitSyncService(IGitCommandExecutor executor)
		{
			_executor = executor;
		}

		// Public methods
		public async Task PushAsync(string repoPath, CancellationToken cancellationToken = default) =>
			await _executor.ExecuteAsync(repoPath, ["push", "-u", "origin", "HEAD"], cancellationToken);

		public async Task PullAsync(string repoPath, CancellationToken cancellationToken = default) =>
			await _executor.ExecuteAsync(repoPath, ["pull"], cancellationToken);

		public async Task FetchRepositoryAsync(string repoPath, CancellationToken cancellationToken = default) =>
			await _executor.ExecuteAsync(repoPath, ["fetch", "--all", "--prune"], cancellationToken);
	}
}
