using ParekGIT.Core.Git.Services;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Core.Models;

namespace ParekGIT.Core.Tests.Git.Services
{
	public class GitBranchServiceTests
	{
		private const string RepoPath = @"C:\Repos\Sample";

		// Public tests
		[Fact]
		public async Task GetBranchesAsync_ValidOutput_ExecutesBranchCommandAndParsesResult()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("refs/heads/main\u001fmain\u001f*\u001forigin/main\u001f1111111");
			var service = new GitBranchService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			var result = (await service.GetBranchesAsync(RepoPath)).ToList();

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["branch", "--all", "--format=%(refname)%1f%(refname:short)%1f%(HEAD)%1f%(upstream:short)%1f%(objectname)"], call.Args);
			var branch = Assert.Single(result);
			Assert.Equal("main", branch.Name);
			Assert.True(branch.IsCurrent);
			Assert.Equal("origin/main", branch.RemoteBranch);
			Assert.Equal("1111111", branch.TargetCommitHash);
		}

		[Fact]
		public async Task CheckoutBranchAsync_LocalBranch_ExecutesCheckoutWithoutTrackFlag()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitBranchService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			await service.CheckoutBranchAsync(RepoPath, "feature/ui", isRemote: false);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["checkout", "feature/ui"], call.Args);
		}

		[Fact]
		public async Task CheckoutBranchAsync_RemoteBranch_ExecutesCheckoutWithTrackFlag()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitBranchService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			await service.CheckoutBranchAsync(RepoPath, "origin/feature/ui", isRemote: true);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["checkout", "-t", "origin/feature/ui"], call.Args);
		}

		[Fact]
		public async Task CreateBranchAsync_ValidBranchName_ExecutesCheckoutNewBranch()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitBranchService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			await service.CreateBranchAsync(RepoPath, "feature/new");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["checkout", "-b", "feature/new"], call.Args);
		}

		[Fact]
		public async Task CreateBranchFromCommitAsync_ValidNameAndHash_ExecutesCheckoutNewBranchAtCommit()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitBranchService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			await service.CreateBranchFromCommitAsync(RepoPath, "hotfix/1", "abc1234");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["checkout", "-b", "hotfix/1", "abc1234"], call.Args);
		}

		[Fact]
		public async Task RenameBranchAsync_OldAndNewName_ExecutesBranchMove()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitBranchService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			await service.RenameBranchAsync(RepoPath, "old-name", "new-name");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["branch", "-m", "old-name", "new-name"], call.Args);
		}

		[Fact]
		public async Task DeleteBranchAsync_ValidBranchName_ExecutesSafeDelete()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitBranchService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			await service.DeleteBranchAsync(RepoPath, "feature/done");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["branch", "-d", "feature/done"], call.Args);
		}

		[Fact]
		public async Task ForceDeleteBranchAsync_ValidBranchName_ExecutesForceDelete()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitBranchService(executor, new FakeLogger(), new FakeGitStatusService());

			// Act
			await service.ForceDeleteBranchAsync(RepoPath, "feature/abandoned");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["branch", "-D", "feature/abandoned"], call.Args);
		}

		[Fact]
		public async Task DeleteRemoteBranchAsync_ValidRemoteAndBranch_ExecutesPushDeleteWithToken()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitBranchService(executor, new FakeLogger(), new FakeGitStatusService());
			using var cts = new CancellationTokenSource();

			// Act
			await service.DeleteRemoteBranchAsync(RepoPath, "origin", "feature/old", cts.Token);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["push", "origin", "-d", "feature/old"], call.Args);
			Assert.Equal(cts.Token, call.CancellationToken);
		}

		[Fact]
		public async Task MergeBranchesAsync_DirtyWorkingTree_ThrowsBeforeExecutingGitCommands()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var status = new FakeGitStatusService([new GitFileStatus(" M", "Program.cs")]);
			var service = new GitBranchService(executor, new FakeLogger(), status);

			// Act
			Func<Task> act = () => service.MergeBranchesAsync(RepoPath, "feature", "main");

			// Assert
			var ex = await Assert.ThrowsAsync<Exception>(act);
			Assert.Contains("Uncommitted changes", ex.Message);
			Assert.Empty(executor.Calls);
		}

		[Fact]
		public async Task MergeBranchesAsync_CleanWorkingTreeAndNoConflicts_ChecksOutTargetAndMergesSource()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var logger = new FakeLogger();
			var service = new GitBranchService(executor, logger, new FakeGitStatusService());

			// Act
			await service.MergeBranchesAsync(RepoPath, "feature", "main");

			// Assert
			Assert.Equal(2, executor.Calls.Count);
			Assert.Equal<string>(["checkout", "main"], executor.Calls[0].Args);
			Assert.Equal<string>(["merge", "feature"], executor.Calls[1].Args);
			Assert.Empty(logger.Warnings);
		}

		[Theory]
		[InlineData("Git command failed: exit 1. CONFLICT (content): Merge conflict in Program.cs")]
		[InlineData("Git command failed: exit 1. Automatic merge failed; fix conflicts and then commit")]
		public async Task MergeBranchesAsync_MergeConflict_LogsWarningAbortsMergeAndThrowsFriendlyException(string gitError)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput();
			executor.EnqueueException(new InvalidOperationException(gitError));
			executor.EnqueueOutput();
			var logger = new FakeLogger();
			var service = new GitBranchService(executor, logger, new FakeGitStatusService());

			// Act
			Func<Task> act = () => service.MergeBranchesAsync(RepoPath, "feature", "main");

			// Assert
			var ex = await Assert.ThrowsAsync<Exception>(act);
			Assert.Equal("Merge conflict occurred while merging 'feature' -> 'main'. Merge aborted.", ex.Message);
			Assert.Equal(3, executor.Calls.Count);
			Assert.Equal<string>(["checkout", "main"], executor.Calls[0].Args);
			Assert.Equal<string>(["merge", "feature"], executor.Calls[1].Args);
			Assert.Equal<string>(["merge", "--abort"], executor.Calls[2].Args);
			var warning = Assert.Single(logger.Warnings);
			Assert.Contains("'feature' -> 'main'", warning);
		}

		[Fact]
		public async Task MergeBranchesAsync_NonConflictFailure_RethrowsWithoutAborting()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput();
			executor.EnqueueException(new InvalidOperationException("fatal: 'unknown' does not point to a commit"));
			var logger = new FakeLogger();
			var service = new GitBranchService(executor, logger, new FakeGitStatusService());

			// Act
			Func<Task> act = () => service.MergeBranchesAsync(RepoPath, "unknown", "main");

			// Assert
			await Assert.ThrowsAsync<InvalidOperationException>(act);
			Assert.Equal(2, executor.Calls.Count);
			Assert.Empty(logger.Warnings);
		}

		// Private helpers
		private sealed record ExecutedCommand(
			string? RepoPath,
			IReadOnlyList<string> Args,
			CancellationToken CancellationToken,
			IReadOnlyList<int> SuccessExitCodes
		);

		private sealed class FakeGitCommandExecutor : IGitCommandExecutor
		{
			private readonly Queue<Func<string>> _handlers = new();

			public List<ExecutedCommand> Calls { get; } = [];

			public void EnqueueOutput(string output = "") => _handlers.Enqueue(() => output);

			public void EnqueueException(Exception exception) => _handlers.Enqueue(() => throw exception);

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, params int[] successExitCodes) =>
				RecordAndExecute(new ExecutedCommand(repoPath, [.. args], CancellationToken.None, [.. successExitCodes]));

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, CancellationToken cancellationToken, params int[] successExitCodes) =>
				RecordAndExecute(new ExecutedCommand(repoPath, [.. args], cancellationToken, [.. successExitCodes]));

			private Task<string> RecordAndExecute(ExecutedCommand command)
			{
				Calls.Add(command);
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
