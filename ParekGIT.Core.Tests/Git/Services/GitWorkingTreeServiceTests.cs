using ParekGIT.Core.Git.Services;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Core.Tests.Git.Services
{
	public class GitWorkingTreeServiceTests
	{
		private const string RepoPath = @"C:\Repos\Sample";

		// Public tests
		[Fact]
		public async Task CommitAsync_NullFiles_ThrowsExceptionWithoutRunningCommands()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitWorkingTreeService(executor, new FakeFileSystemService());

			// Act
			Func<Task> act = () => service.CommitAsync(RepoPath, "feat: test", "", null!);

			// Assert
			var ex = await Assert.ThrowsAsync<Exception>(act);
			Assert.Equal("Cannot commit without changes.", ex.Message);
			Assert.Empty(executor.Calls);
		}

		[Fact]
		public async Task CommitAsync_EmptyFiles_ThrowsExceptionWithoutRunningCommands()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitWorkingTreeService(executor, new FakeFileSystemService());

			// Act
			Func<Task> act = () => service.CommitAsync(RepoPath, "feat: test", "", []);

			// Assert
			var ex = await Assert.ThrowsAsync<Exception>(act);
			Assert.Equal("Cannot commit without changes.", ex.Message);
			Assert.Empty(executor.Calls);
		}

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("   ")]
		public async Task CommitAsync_WithoutDescription_ResetsStagesSelectedFilesAndCommitsSingleMessage(string? desc)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitWorkingTreeService(executor, new FakeFileSystemService());

			// Act
			await service.CommitAsync(RepoPath, "feat: add service", desc!, ["src/A.cs", "src/B.cs"]);

			// Assert
			Assert.Equal(3, executor.Calls.Count);
			Assert.Equal<string>(["reset"], executor.Calls[0].Args);
			Assert.Equal<string>(["add", "--", "src/A.cs", "src/B.cs"], executor.Calls[1].Args);
			Assert.Equal<string>(["commit", "-m", "feat: add service"], executor.Calls[2].Args);
		}

		[Fact]
		public async Task CommitAsync_WithDescription_AppendsSecondMessageArgument()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitWorkingTreeService(executor, new FakeFileSystemService());

			// Act
			await service.CommitAsync(RepoPath, "feat: add service", "Detailed body text", ["src/A.cs"]);

			// Assert
			Assert.Equal(3, executor.Calls.Count);
			Assert.Equal<string>(["commit", "-m", "feat: add service", "-m", "Detailed body text"], executor.Calls[2].Args);
		}

		[Theory]
		[InlineData("")]
		[InlineData("   ")]
		public async Task DiscardChangeAsync_CleanFile_ChecksStatusAndReturnsWithoutDiscarding(string statusOutput)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput(statusOutput);
			var service = new GitWorkingTreeService(executor, new FakeFileSystemService());

			// Act
			await service.DiscardChangeAsync(RepoPath, "src/Clean.cs");

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["status", "--porcelain", "--", "src/Clean.cs"], call.Args);
		}

		[Fact]
		public async Task DiscardChangeAsync_UntrackedFile_ExecutesCleanForce()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("?? src/Untracked.cs");
			var service = new GitWorkingTreeService(executor, new FakeFileSystemService());

			// Act
			await service.DiscardChangeAsync(RepoPath, "src/Untracked.cs");

			// Assert
			Assert.Equal(2, executor.Calls.Count);
			Assert.Equal<string>(["status", "--porcelain", "--", "src/Untracked.cs"], executor.Calls[0].Args);
			Assert.Equal<string>(["clean", "-f", "--", "src/Untracked.cs"], executor.Calls[1].Args);
		}

		[Theory]
		[InlineData("A  src/Added.cs")]
		[InlineData("AM src/Added.cs")]
		[InlineData("AD src/Added.cs")]
		public async Task DiscardChangeAsync_StagedNewFile_RestoresStagedAndCleansFile(string statusOutput)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput(statusOutput);
			var service = new GitWorkingTreeService(executor, new FakeFileSystemService());

			// Act
			await service.DiscardChangeAsync(RepoPath, "src/Added.cs");

			// Assert
			Assert.Equal(3, executor.Calls.Count);
			Assert.Equal<string>(["status", "--porcelain", "--", "src/Added.cs"], executor.Calls[0].Args);
			Assert.Equal<string>(["restore", "--staged", "--", "src/Added.cs"], executor.Calls[1].Args);
			Assert.Equal<string>(["clean", "-f", "--", "src/Added.cs"], executor.Calls[2].Args);
		}

		[Theory]
		[InlineData(" M src/Tracked.cs")]
		[InlineData("M  src/Tracked.cs")]
		[InlineData("MM src/Tracked.cs")]
		[InlineData(" D src/Tracked.cs")]
		public async Task DiscardChangeAsync_ModifiedOrDeletedTrackedFile_RestoresStagedAndWorktree(string statusOutput)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput(statusOutput);
			var service = new GitWorkingTreeService(executor, new FakeFileSystemService());

			// Act
			await service.DiscardChangeAsync(RepoPath, "src/Tracked.cs");

			// Assert
			Assert.Equal(2, executor.Calls.Count);
			Assert.Equal<string>(["status", "--porcelain", "--", "src/Tracked.cs"], executor.Calls[0].Args);
			Assert.Equal<string>(["restore", "--staged", "--worktree", "--", "src/Tracked.cs"], executor.Calls[1].Args);
		}

		[Fact]
		public async Task DiscardAllChangesAsync_ValidRepo_ExecutesHardResetAndCleanDirectories()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitWorkingTreeService(executor, new FakeFileSystemService());

			// Act
			await service.DiscardAllChangesAsync(RepoPath);

			// Assert
			Assert.Equal(2, executor.Calls.Count);
			Assert.Equal<string>(["reset", "--hard", "HEAD"], executor.Calls[0].Args);
			Assert.Equal<string>(["clean", "-fd"], executor.Calls[1].Args);
		}

		[Fact]
		public async Task IgnoreFileAsync_MissingGitignore_WritesNormalizedPatternAndUntracksNonRecursively()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var fileSystem = new FakeFileSystemService { Exists = false };
			var service = new GitWorkingTreeService(executor, fileSystem);

			// Act
			await service.IgnoreFileAsync(RepoPath, @"config\secrets.json");

			// Assert
			Assert.Equal(Path.Combine(RepoPath, ".gitignore"), fileSystem.AppendedPath);
			Assert.Equal("config/secrets.json" + Environment.NewLine, fileSystem.AppendedContent);
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["rm", "--cached", "--ignore-unmatch", "--", @"config\secrets.json"], call.Args);
		}

		[Fact]
		public async Task IgnoreFileAsync_EmptyExistingGitignore_WritesPatternWithoutLeadingNewline()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var fileSystem = new FakeFileSystemService
			{
				Exists = true,
				Lines = [],
				FileSize = 0
			};
			var service = new GitWorkingTreeService(executor, fileSystem);

			// Act
			await service.IgnoreFileAsync(RepoPath, "secrets.json");

			// Assert
			Assert.Equal("secrets.json" + Environment.NewLine, fileSystem.AppendedContent);
		}

		[Fact]
		public async Task IgnoreFileAsync_NonEmptyGitignoreWithoutPattern_PrependsNewlineBeforePattern()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var fileSystem = new FakeFileSystemService
			{
				Exists = true,
				Lines = ["bin/", "obj/"],
				FileSize = 10
			};
			var service = new GitWorkingTreeService(executor, fileSystem);

			// Act
			await service.IgnoreFileAsync(RepoPath, "secrets.json");

			// Assert
			Assert.Equal(Environment.NewLine + "secrets.json" + Environment.NewLine, fileSystem.AppendedContent);
		}

		[Fact]
		public async Task IgnoreFileAsync_PatternAlreadyInGitignore_SkipsAppendingButStillRunsRmCached()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var fileSystem = new FakeFileSystemService
			{
				Exists = true,
				Lines = ["  config/secrets.json  "],
				FileSize = 24
			};
			var service = new GitWorkingTreeService(executor, fileSystem);

			// Act
			await service.IgnoreFileAsync(RepoPath, @"config\secrets.json");

			// Assert
			Assert.Null(fileSystem.AppendedContent);
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["rm", "--cached", "--ignore-unmatch", "--", @"config\secrets.json"], call.Args);
		}

		[Fact]
		public async Task IgnoreFolderAsync_BackslashPath_NormalizesTrailingSlashAndUntracksRecursively()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var fileSystem = new FakeFileSystemService { Exists = false };
			var service = new GitWorkingTreeService(executor, fileSystem);

			// Act
			await service.IgnoreFolderAsync(RepoPath, @"artifacts\logs\");

			// Assert
			Assert.Equal("artifacts/logs/" + Environment.NewLine, fileSystem.AppendedContent);
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["rm", "--cached", "-r", "--ignore-unmatch", "--", @"artifacts\logs\"], call.Args);
		}

		[Fact]
		public async Task IgnoreExtensionAsync_FileWithoutExtension_ThrowsArgumentException()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var fileSystem = new FakeFileSystemService();
			var service = new GitWorkingTreeService(executor, fileSystem);

			// Act
			Func<Task> act = () => service.IgnoreExtensionAsync(RepoPath, "Dockerfile");

			// Assert
			var ex = await Assert.ThrowsAsync<ArgumentException>(act);
			Assert.Contains("Dockerfile", ex.Message);
			Assert.Null(fileSystem.AppendedContent);
			Assert.Empty(executor.Calls);
		}

		[Fact]
		public async Task IgnoreExtensionAsync_FileWithExtension_AppendsWildcardAndUntracksWildcardRecursively()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var fileSystem = new FakeFileSystemService { Exists = false };
			var service = new GitWorkingTreeService(executor, fileSystem);

			// Act
			await service.IgnoreExtensionAsync(RepoPath, @"logs\debug.log");

			// Assert
			Assert.Equal("*.log" + Environment.NewLine, fileSystem.AppendedContent);
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["rm", "--cached", "-r", "--ignore-unmatch", "--", "*.log"], call.Args);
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

		private sealed class FakeFileSystemService : IFileSystemService
		{
			public bool Exists { get; init; }
			public string[] Lines { get; init; } = [];
			public long FileSize { get; init; }
			public string? AppendedPath { get; private set; }
			public string? AppendedContent { get; private set; }

			public bool FileExists(string path) => Exists;
			public Task<string[]> ReadAllLinesAsync(string path) => Task.FromResult(Lines);
			public Task<long> GetFileSizeAsync(string path) => Task.FromResult(FileSize);

			public Task AppendAllTextAsync(string path, string content)
			{
				AppendedPath = path;
				AppendedContent = content;
				return Task.CompletedTask;
			}

			public bool DirectoryExists(string path) => throw new NotSupportedException();
			public Task CreateDirectoryAsync(string path) => throw new NotSupportedException();
			public Task<string> ReadAllTextAsync(string path) => throw new NotSupportedException();
			public Task<byte[]> ReadBytesAsync(string path, int maxCount) => throw new NotSupportedException();
			public Task WriteAllTextAsync(string path, string content) => throw new NotSupportedException();
			public Task WriteAllTextAtomicAsync(string path, string content) => throw new NotSupportedException();
			public Task<IEnumerable<string>> GetFileSystemEntriesAsync(string path, string searchPattern, SearchOption searchOption) => throw new NotSupportedException();
			public Task<IEnumerable<string>> EnumerateFilesAsync(string dir, string pattern) => throw new NotSupportedException();
			public Task<DateTime> GetDirectoryLastAccessTimeUtcAsync(string path) => throw new NotSupportedException();
			public Task MoveDirectoryToRecycleBinAsync(string path) => throw new NotSupportedException();
			public Task DeleteFileAsync(string path) => throw new NotSupportedException();
		}
	}
}
