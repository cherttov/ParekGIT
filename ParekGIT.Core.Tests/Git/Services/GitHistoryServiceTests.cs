using ParekGIT.Core.Git.Services;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Core.Models;

namespace ParekGIT.Core.Tests.Git.Services
{
	public class GitHistoryServiceTests
	{
		private const string RepoPath = @"C:\Repos\Sample";

		// Public tests
		[Fact]
		public async Task GetBranchHistoryAsync_DefaultSkipAndTake_ExecutesLogAndParsesCommits()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("abc1234\u001fInitial commit\u001fLine 1\nLine 2\u001fJane Doe\u001fjane@example.com\u001f2 hours ago\u001f1700000000\u001e");

			var service = new GitHistoryService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			var commits = (await service.GetBranchHistoryAsync(RepoPath, "main")).ToList();

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["log", "main", "--skip", "0", "-n", "50",
				"--pretty=format:%H%x1f%s%x1f%b%x1f%an%x1f%ae%x1f%ar%x1f%at%x1e"], call.Args);
			var commit = Assert.Single(commits);
			Assert.Equal("abc1234", commit.Hash);
			Assert.Equal("Initial commit", commit.Message);
			Assert.Equal("Line 1\nLine 2", commit.Description);
			Assert.Equal("Jane Doe", commit.Author.Name);
			Assert.Equal("jane@example.com", commit.Author.Email);
			Assert.Equal("2 hours ago", commit.TimeAgo);
		}

		[Fact]
		public async Task GetBranchHistoryAsync_CustomSkipAndTake_ForwardsPaginationArguments()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitHistoryService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			await service.GetBranchHistoryAsync(RepoPath, "feature/auth", skip: 25, take: 10);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["log", "feature/auth", "--skip", "25", "-n", "10",
				"--pretty=format:%H%x1f%s%x1f%b%x1f%an%x1f%ae%x1f%ar%x1f%at%x1e"], call.Args);
		}

		[Fact]
		public async Task GetCommitDetailsAsync_ValidHash_ExecutesShowAndParsesDetails()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("Jane Doe\u001fjane@example.com\u001ffeat: add history\n\nA\tsrc/History.cs");
			var service = new GitHistoryService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			var details = await service.GetCommitDetailsAsync(RepoPath, "deadbeef");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["show", "--diff-merges=first-parent", "--name-status", "--format=%an%x1f%ae%x1f%s", "deadbeef"], call.Args);
			Assert.Equal("Jane Doe", details.Author.Name);
			Assert.Equal("jane@example.com", details.Author.Email);
			Assert.Equal("feat: add history", details.Message);
			var file = Assert.Single(details.Files);
			Assert.Equal("A", file.StatusCode);
			Assert.Equal("src/History.cs", file.Path);
		}

		[Fact]
		public async Task CheckoutCommitAsync_DirtyWorkingTree_ThrowsBeforeExecutingCheckout()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var status = new FakeGitStatusService([new GitFileStatus(" M", "Program.cs")]);
			var service = new GitHistoryService(executor, new FakeLogger(), status);

			// Act
			Func<Task> act = () => service.CheckoutCommitAsync(RepoPath, "abc1234");

			// Assert
			await Assert.ThrowsAsync<Exception>(act);
			Assert.Empty(executor.Calls);
		}

		[Fact]
		public async Task CheckoutCommitAsync_CleanWorkingTree_ExecutesDetachedCheckout()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitHistoryService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			await service.CheckoutCommitAsync(RepoPath, "abc1234");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["checkout", "--detach", "abc1234"], call.Args);
		}

		[Fact]
		public async Task RevertCommitAsync_DirtyWorkingTree_ThrowsBeforeExecutingRevert()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var status = new FakeGitStatusService([new GitFileStatus("??", "NewFile.cs")]);
			var service = new GitHistoryService(executor, new FakeLogger(), status);

			// Act
			Func<Task> act = () => service.RevertCommitAsync(RepoPath, "abc1234");

			// Assert
			await Assert.ThrowsAsync<Exception>(act);
			Assert.Empty(executor.Calls);
		}

		[Fact]
		public async Task RevertCommitAsync_CleanWorkingTreeAndNoConflict_ExecutesRevertNoEdit()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var logger = new FakeLogger();
			var service = new GitHistoryService(executor, logger, new FakeGitStatusService());

			// Act
			await service.RevertCommitAsync(RepoPath, "abc1234");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["revert", "--no-edit", "abc1234"], call.Args);
			Assert.Empty(logger.Warnings);
		}

		[Theory]
		[InlineData("Git command failed: exit 1. CONFLICT (content): Merge conflict in Program.cs")]
		[InlineData("Git command failed: exit 1. error: could not revert abc1234")]
		public async Task RevertCommitAsync_ConflictError_LogsWarningAbortsRevertAndThrows(string gitError)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueException(new InvalidOperationException(gitError));
			executor.EnqueueOutput();
			var logger = new FakeLogger();
			var service = new GitHistoryService(executor, logger, new FakeGitStatusService());

			// Act
			Func<Task> act = () => service.RevertCommitAsync(RepoPath, "abc1234");

			// Assert
			var ex = await Assert.ThrowsAsync<Exception>(act);
			Assert.Equal("Merge conflict while reverting changes.", ex.Message);
			Assert.Equal(2, executor.Calls.Count);
			Assert.Equal<string>(["revert", "--no-edit", "abc1234"], executor.Calls[0].Args);
			Assert.Equal<string>(["revert", "--abort"], executor.Calls[1].Args);
			var warning = Assert.Single(logger.Warnings);
			Assert.Contains("abc1234", warning);
		}

		[Fact]
		public async Task RevertCommitAsync_NonConflictError_RethrowsWithoutAborting()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueException(new InvalidOperationException("fatal: bad revision 'invalid'"));
			var logger = new FakeLogger();
			var service = new GitHistoryService(executor, logger, new FakeGitStatusService());

			// Act
			Func<Task> act = () => service.RevertCommitAsync(RepoPath, "invalid");

			// Assert
			await Assert.ThrowsAsync<InvalidOperationException>(act);
			Assert.Single(executor.Calls);
			Assert.Empty(logger.Warnings);
		}

		// Private helpers
		private sealed record ExecutedCommand(string? RepoPath, IReadOnlyList<string> Args);

		private sealed class FakeGitCommandExecutor : IGitCommandExecutor
		{
			private readonly Queue<Func<string>> _handlers = new();

			public List<ExecutedCommand> Calls { get; } = [];

			public void EnqueueOutput(string output = "") => _handlers.Enqueue(() => output);

			public void EnqueueException(Exception exception) => _handlers.Enqueue(() => throw exception);

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, params int[] successExitCodes)
			{
				Calls.Add(new ExecutedCommand(repoPath, [.. args]));
				try
				{
					string output = _handlers.Count > 0 ? _handlers.Dequeue()() : string.Empty;
					return Task.FromResult(output);
				}
				catch (Exception ex)
				{
					return Task.FromException<string>(ex);
				}
			}

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, CancellationToken cancellationToken, params int[] successExitCodes) =>
				ExecuteAsync(repoPath, args, successExitCodes);
		}

		private sealed class FakeLogger : ILogger
		{
			public List<string> Warnings { get; } = [];

			public Task LogErrorAsync(string message, Exception? exception = null) => Task.CompletedTask;

			public Task LogInfoAsync(string message) => Task.CompletedTask;

			public Task LogWarningAsync(string message)
			{
				Warnings.Add(message);
				return Task.CompletedTask;
			}
		}

		private sealed class FakeGitStatusService(IEnumerable<GitFileStatus>? statuses = null) : IGitStatusService
		{
			public Task<IEnumerable<GitFileStatus>> GetStatusAsync(string repoPath) => Task.FromResult(statuses ?? []);
			public Task<string> GetFileDiffAsync(string repoPath, string filePath) => throw new NotSupportedException();
			public Task<string> GetHistoryFileDiffAsync(string repoPath, string commitHash, string filePath) => throw new NotSupportedException();
			public Task<int> GetCommitsAheadAsync(string repoPath) => throw new NotSupportedException();
			public Task<int> GetCommitsBehindAsync(string repoPath) => throw new NotSupportedException();
			public Task<string?> GetRemoteUrlAsync(string repoPath) => throw new NotSupportedException();
		}
	}
}
