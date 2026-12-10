using ParekGIT.Core.Git.Services;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Core.Tests.Git.Services
{
	public class GitConfigServiceTests
	{
		private const string RepoPath = @"C:\Repos\Sample";

		// Public tests
		[Fact]
		public async Task GetGlobalConfigAsync_DefaultNullRepoPath_ExecutesGlobalGetRegexpAllowingExitCode1()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("user.name Jane Doe\nuser.email jane@example.com");
			var service = new GitConfigService(executor);

			// Act
			var result = await service.GetGlobalConfigAsync();

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Null(call.RepoPath);
			Assert.Equal<string>(["config", "--global", "--get-regexp", @"^user\.(name|email)$"], call.Args);
			Assert.Equal<int>([1], call.SuccessExitCodes);
			Assert.Equal("Jane Doe", result.Name);
			Assert.Equal("jane@example.com", result.Email);
		}

		[Fact]
		public async Task GetLocalConfigAsync_EmptyOutput_ExecutesLocalGetRegexpAndReturnsEmptyConfig()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput(string.Empty);
			var service = new GitConfigService(executor);

			// Act
			var result = await service.GetLocalConfigAsync(RepoPath);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["config", "--local", "--get-regexp", @"^user\.(name|email)$"], call.Args);
			Assert.Equal<int>([1], call.SuccessExitCodes);
			Assert.Equal(string.Empty, result.Name);
			Assert.Equal(string.Empty, result.Email);
		}

		[Fact]
		public async Task SaveLocalConfigAsync_NonEmptyNameAndEmail_SetsBothLocalValues()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitConfigService(executor);

			// Act
			await service.SaveLocalConfigAsync(RepoPath, "Jane Doe", "jane@example.com");

			// Assert
			Assert.Equal(2, executor.Calls.Count);
			Assert.Equal(RepoPath, executor.Calls[0].RepoPath);
			Assert.Equal<string>(["config", "--local", "user.name", "Jane Doe"], executor.Calls[0].Args);
			Assert.Empty(executor.Calls[0].SuccessExitCodes);
			Assert.Equal(RepoPath, executor.Calls[1].RepoPath);
			Assert.Equal<string>(["config", "--local", "user.email", "jane@example.com"], executor.Calls[1].Args);
			Assert.Empty(executor.Calls[1].SuccessExitCodes);
		}

		[Theory]
		[InlineData(null, null)]
		[InlineData("", "")]
		[InlineData("   ", "\t")]
		public async Task SaveLocalConfigAsync_NullOrWhitespaceValues_UnsetsBothKeysAllowingExitCode5(string? name, string? email)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitConfigService(executor);

			// Act
			await service.SaveLocalConfigAsync(RepoPath, name!, email!);

			// Assert
			Assert.Equal(2, executor.Calls.Count);
			Assert.Equal<string>(["config", "--local", "--unset", "user.name"], executor.Calls[0].Args);
			Assert.Equal<int>([5], executor.Calls[0].SuccessExitCodes);
			Assert.Equal<string>(["config", "--local", "--unset", "user.email"], executor.Calls[1].Args);
			Assert.Equal<int>([5], executor.Calls[1].SuccessExitCodes);
		}

		[Fact]
		public async Task SaveGlobalConfigAsync_ValidNameAndEmptyEmail_SetsGlobalNameAndUnsetsGlobalEmail()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitConfigService(executor);

			// Act
			await service.SaveGlobalConfigAsync(null, "Jane Doe", "   ");

			// Assert
			Assert.Equal(2, executor.Calls.Count);
			Assert.Null(executor.Calls[0].RepoPath);
			Assert.Equal<string>(["config", "--global", "user.name", "Jane Doe"], executor.Calls[0].Args);
			Assert.Empty(executor.Calls[0].SuccessExitCodes);
			Assert.Null(executor.Calls[1].RepoPath);
			Assert.Equal<string>(["config", "--global", "--unset", "user.email"], executor.Calls[1].Args);
			Assert.Equal<int>([5], executor.Calls[1].SuccessExitCodes);
		}

		// Private helpers
		private sealed record ExecutedCommand(
			string? RepoPath,
			IReadOnlyList<string> Args,
			IReadOnlyList<int> SuccessExitCodes
		);

		private sealed class FakeGitCommandExecutor : IGitCommandExecutor
		{
			private readonly Queue<string> _outputs = new();

			public List<ExecutedCommand> Calls { get; } = [];

			public void EnqueueOutput(string output) => _outputs.Enqueue(output);

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, params int[] successExitCodes)
			{
				Calls.Add(new ExecutedCommand(repoPath, [.. args], [.. successExitCodes]));
				return Task.FromResult(_outputs.Count > 0 ? _outputs.Dequeue() : string.Empty);
			}

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, CancellationToken cancellationToken, params int[] successExitCodes) =>
				ExecuteAsync(repoPath, args, successExitCodes);
		}
	}
}
