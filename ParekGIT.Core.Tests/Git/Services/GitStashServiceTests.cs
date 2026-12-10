using ParekGIT.Core.Git.Services;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Core.Tests.Git.Services
{
	public class GitStashServiceTests
	{
		private const string RepoPath = @"C:\Repos\Sample";

		// Public tests
		[Fact]
		public async Task GetStashesAsync_ValidOutput_ExecutesStashListAndParsesResult()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("stash@{0}\u001fabc1234\u001fWIP on main: save progress");
			var service = new GitStashService(executor);

			// Act
			var stashes = (await service.GetStashesAsync(RepoPath)).ToList();

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["stash", "list", "--format=%gd%x1f%H%x1f%s"], call.Args);
			var stash = Assert.Single(stashes);
			Assert.Equal("stash@{0}", stash.Selector);
			Assert.Equal("abc1234", stash.CommitHash);
			Assert.Equal("main", stash.BranchName);
		}

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("   ")]
		public async Task StashSaveAsync_EmptyMessageAndNoFiles_ExecutesStashPushIncludeUntrackedOnly(string? message)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitStashService(executor);

			// Act
			await service.StashSaveAsync(RepoPath, message!, []);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["stash", "push", "--include-untracked"], call.Args);
		}

		[Fact]
		public async Task StashSaveAsync_NullFilesAndValidMessage_AppendsMessageFlagWithoutPathspec()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitStashService(executor);

			// Act
			await service.StashSaveAsync(RepoPath, "WIP UI refactor", null!);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["stash", "push", "--include-untracked", "-m", "WIP UI refactor"], call.Args);
		}

		[Fact]
		public async Task StashSaveAsync_BlankMessageAndSpecificFiles_AppendsDoubleDashAndFiles()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitStashService(executor);

			// Act
			await service.StashSaveAsync(RepoPath, "", ["src/A.cs", "src/B.cs"]);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["stash", "push", "--include-untracked", "--", "src/A.cs", "src/B.cs"], call.Args);
		}

		[Fact]
		public async Task StashSaveAsync_ValidMessageAndSpecificFiles_IncludesMessageAndPathspec()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitStashService(executor);

			// Act
			await service.StashSaveAsync(RepoPath, "Partial stash", ["src/A.cs"]);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["stash", "push", "--include-untracked", "-m", "Partial stash", "--", "src/A.cs"], call.Args);
		}

		[Fact]
		public async Task StashPopAsync_ValidSelector_ExecutesStashPop()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitStashService(executor);

			// Act
			await service.StashPopAsync(RepoPath, "stash@{1}");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["stash", "pop", "stash@{1}"], call.Args);
		}

		[Fact]
		public async Task StashDropAsync_ValidSelector_ExecutesStashDrop()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitStashService(executor);

			// Act
			await service.StashDropAsync(RepoPath, "stash@{2}");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["stash", "drop", "stash@{2}"], call.Args);
		}

		// Private helpers
		private sealed record ExecutedCommand(string? RepoPath, IReadOnlyList<string> Args);

		private sealed class FakeGitCommandExecutor : IGitCommandExecutor
		{
			private readonly Queue<string> _outputs = new();

			public List<ExecutedCommand> Calls { get; } = [];

			public void EnqueueOutput(string output) => _outputs.Enqueue(output);

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, params int[] successExitCodes)
			{
				Calls.Add(new ExecutedCommand(repoPath, [.. args]));
				return Task.FromResult(_outputs.Count > 0 ? _outputs.Dequeue() : string.Empty);
			}

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, CancellationToken cancellationToken, params int[] successExitCodes) =>
				ExecuteAsync(repoPath, args, successExitCodes);
		}
	}
}
