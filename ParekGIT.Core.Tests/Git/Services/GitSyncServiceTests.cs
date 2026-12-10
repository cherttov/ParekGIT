using ParekGIT.Core.Git.Services;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Core.Tests.Git.Services
{
	public class GitSyncServiceTests
	{
		private const string RepoPath = @"C:\Repos\Sample";

		// Public tests
		[Fact]
		public async Task PushAsync_ValidRepo_ExecutesPushUpstreamOriginHeadWithToken()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitSyncService(executor);
			using var cts = new CancellationTokenSource();

			// Act
			await service.PushAsync(RepoPath, cts.Token);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["push", "-u", "origin", "HEAD"], call.Args);
			Assert.Equal(cts.Token, call.CancellationToken);
		}

		[Fact]
		public async Task PullAsync_ValidRepo_ExecutesPullWithToken()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitSyncService(executor);
			using var cts = new CancellationTokenSource();

			// Act
			await service.PullAsync(RepoPath, cts.Token);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["pull"], call.Args);
			Assert.Equal(cts.Token, call.CancellationToken);
		}

		[Fact]
		public async Task FetchRepositoryAsync_ValidRepo_ExecutesFetchAllPruneWithToken()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitSyncService(executor);
			using var cts = new CancellationTokenSource();

			// Act
			await service.FetchRepositoryAsync(RepoPath, cts.Token);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["fetch", "--all", "--prune"], call.Args);
			Assert.Equal(cts.Token, call.CancellationToken);
		}

		// Private helpers
		private sealed record ExecutedCommand(
			string? RepoPath,
			IReadOnlyList<string> Args,
			CancellationToken CancellationToken
		);

		private sealed class FakeGitCommandExecutor : IGitCommandExecutor
		{
			public List<ExecutedCommand> Calls { get; } = [];

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, params int[] successExitCodes) =>
				ExecuteAsync(repoPath, args, CancellationToken.None, successExitCodes);

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, CancellationToken cancellationToken, params int[] successExitCodes)
			{
				Calls.Add(new ExecutedCommand(repoPath, [.. args], cancellationToken));
				return Task.FromResult(string.Empty);
			}
		}
	}
}
