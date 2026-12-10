using ParekGIT.Core.Git.Services;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Core.Models;

namespace ParekGIT.Core.Tests.Git.Services
{
	public class GitStatusServiceExtensionsTests
	{
		private const string RepoPath = @"C:\Repos\Sample";

		// Public tests
		[Fact]
		public async Task EnsureCleanWorkingTreeAsync_NoChanges_CompletesWithoutThrowing()
		{
			// Arrange
			var statusService = new FakeGitStatusService([]);

			// Act
			await statusService.EnsureCleanWorkingTreeAsync(RepoPath);

			// Assert
			Assert.Equal(RepoPath, statusService.LastRepoPath);
		}

		[Fact]
		public async Task EnsureCleanWorkingTreeAsync_WithUncommittedChanges_ThrowsException()
		{
			// Arrange
			var statusService = new FakeGitStatusService([new GitFileStatus(" M", "src/App.cs")]);

			// Act
			Func<Task> act = () => statusService.EnsureCleanWorkingTreeAsync(RepoPath);

			// Assert
			var ex = await Assert.ThrowsAsync<Exception>(act);
			Assert.Equal("Uncommitted changes are present. Please commit, stash or discard them first.", ex.Message);
		}

		// Private helpers
		private sealed class FakeGitStatusService(IEnumerable<GitFileStatus> statuses) : IGitStatusService
		{
			public string? LastRepoPath { get; private set; }

			public Task<IEnumerable<GitFileStatus>> GetStatusAsync(string repoPath)
			{
				LastRepoPath = repoPath;
				return Task.FromResult(statuses);
			}

			public Task<string> GetFileDiffAsync(string repoPath, string filePath) => throw new NotSupportedException();
			public Task<string> GetHistoryFileDiffAsync(string repoPath, string commitHash, string filePath) => throw new NotSupportedException();
			public Task<int> GetCommitsAheadAsync(string repoPath) => throw new NotSupportedException();
			public Task<int> GetCommitsBehindAsync(string repoPath) => throw new NotSupportedException();
			public Task<string?> GetRemoteUrlAsync(string repoPath) => throw new NotSupportedException();
		}
	}
}
