using System.Text;
using ParekGIT.Core.Git.Services;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Core.Tests.Git.Services
{
	public class GitStatusServiceTests
	{
		private const string RepoPath = @"C:\Repos\Sample";

		// Public tests
		[Fact]
		public async Task GetStatusAsync_PorcelainOutput_ExecutesStatusAndParsesEntries()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput(" M src/Program.cs\0?? src/New.cs\0");
			var service = new GitStatusService(executor, new FakeFileSystemService());

			// Act
			var result = (await service.GetStatusAsync(RepoPath)).ToList();

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["status", "--porcelain", "-z", "-uall"], call.Args);
			Assert.Equal(2, result.Count);
			Assert.Equal(" M", result[0].StatusCode);
			Assert.Equal("src/Program.cs", result[0].Path);
			Assert.Equal("??", result[1].StatusCode);
			Assert.Equal("src/New.cs", result[1].Path);
		}

		[Fact]
		public async Task GetFileDiffAsync_RepoHasHeadAndTrackedDiff_UsesDiffHeadAndReturnsOutput()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("abc123456789");
			executor.EnqueueOutput("@@ -1 +1 @@\n-old\n+new");
			var service = new GitStatusService(executor, new FakeFileSystemService());

			// Act
			string diff = await service.GetFileDiffAsync(RepoPath, "src/Program.cs");

			// Assert
			Assert.Equal("@@ -1 +1 @@\n-old\n+new", diff);
			Assert.Equal(2, executor.Calls.Count);
			Assert.Equal<string>(["rev-parse", "--verify", "--quiet", "HEAD"], executor.Calls[0].Args);
			Assert.Equal<int>([1], executor.Calls[0].SuccessExitCodes);
			Assert.Equal<string>(["diff", "HEAD", "--", "src/Program.cs"], executor.Calls[1].Args);
		}

		[Fact]
		public async Task GetFileDiffAsync_RepoWithoutHead_UsesDiffCached()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput(string.Empty);
			executor.EnqueueOutput("+staged content");
			var service = new GitStatusService(executor, new FakeFileSystemService());

			// Act
			string diff = await service.GetFileDiffAsync(RepoPath, "src/Initial.cs");

			// Assert
			Assert.Equal("+staged content", diff);
			Assert.Equal(2, executor.Calls.Count);
			Assert.Equal<string>(["diff", "--cached", "--", "src/Initial.cs"], executor.Calls[1].Args);
		}

		[Fact]
		public async Task GetFileDiffAsync_EmptyDiffAndFileDoesNotExist_ReturnsEmptyDiff()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("abc1234");
			executor.EnqueueOutput(string.Empty);
			var fileSystem = new FakeFileSystemService { Exists = false };
			var service = new GitStatusService(executor, fileSystem);

			// Act
			string diff = await service.GetFileDiffAsync(RepoPath, "missing.txt");

			// Assert
			Assert.Equal(string.Empty, diff);
		}

		[Fact]
		public async Task GetFileDiffAsync_UntrackedBinaryFile_ReturnsEmptyString()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("abc1234");
			executor.EnqueueOutput(string.Empty);
			var fileSystem = new FakeFileSystemService
			{
				Exists = true,
				Bytes = [0x89, 0x50, 0x4E, 0x00, 0x0D]
			};
			var service = new GitStatusService(executor, fileSystem);

			// Act
			string diff = await service.GetFileDiffAsync(RepoPath, "image.png");

			// Assert
			Assert.Equal(string.Empty, diff);
			Assert.Equal(8000, fileSystem.LastMaxBytesCount);
		}

		[Fact]
		public async Task GetFileDiffAsync_UntrackedEmptyTextFile_ReturnsEmptyString()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("abc1234");
			executor.EnqueueOutput(string.Empty);
			var fileSystem = new FakeFileSystemService
			{
				Exists = true,
				Bytes = [],
				Text = string.Empty
			};
			var service = new GitStatusService(executor, fileSystem);

			// Act
			string diff = await service.GetFileDiffAsync(RepoPath, "empty.txt");

			// Assert
			Assert.Equal(string.Empty, diff);
		}

		[Theory]
		[InlineData("first\r\nsecond\r\n", "+first\n+second")]
		[InlineData("first\nsecond\n", "+first\n+second")]
		[InlineData("first\rsecond\r", "+first\n+second")]
		[InlineData("first\nsecond", "+first\n+second")]
		public async Task GetFileDiffAsync_UntrackedTextFile_StripsSingleTrailingNewlineAndPrefixesPlus(string fileContent, string expectedDiff)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("abc1234");
			executor.EnqueueOutput(string.Empty);
			var fileSystem = new FakeFileSystemService
			{
				Exists = true,
				Bytes = Encoding.UTF8.GetBytes(fileContent),
				Text = fileContent
			};
			var service = new GitStatusService(executor, fileSystem);

			// Act
			string diff = await service.GetFileDiffAsync(RepoPath, "notes.txt");

			// Assert
			Assert.Equal(expectedDiff, diff);
			Assert.Equal(Path.Combine(RepoPath, "notes.txt"), fileSystem.LastCheckedFile);
		}

		[Fact]
		public async Task GetHistoryFileDiffAsync_CommitAndPath_ExecutesShowCommand()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput("diff --git a/file.cs b/file.cs");
			var service = new GitStatusService(executor, new FakeFileSystemService());

			// Act
			string diff = await service.GetHistoryFileDiffAsync(RepoPath, "deadbeef", "src/file.cs");

			// Assert
			Assert.Equal("diff --git a/file.cs b/file.cs", diff);
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["show", "--diff-merges=first-parent", "--format=", "deadbeef", "--", "src/file.cs"], call.Args);
		}

		[Theory]
		[InlineData("4", 4)]
		[InlineData("", 0)]
		[InlineData("not-a-number", 0)]
		public async Task GetCommitsAheadAsync_VariousOutputs_ParsesCountOrDefaultsToZero(string rawOutput, int expected)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput(rawOutput);
			var service = new GitStatusService(executor, new FakeFileSystemService());

			// Act
			int ahead = await service.GetCommitsAheadAsync(RepoPath);

			// Assert
			Assert.Equal(expected, ahead);
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["rev-list", "--count", "@{u}..HEAD"], call.Args);
			Assert.Equal<int>([128], call.SuccessExitCodes);
		}

		[Theory]
		[InlineData("7", 7)]
		[InlineData("", 0)]
		public async Task GetCommitsBehindAsync_VariousOutputs_ParsesCountOrDefaultsToZero(string rawOutput, int expected)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput(rawOutput);
			var service = new GitStatusService(executor, new FakeFileSystemService());

			// Act
			int behind = await service.GetCommitsBehindAsync(RepoPath);

			// Assert
			Assert.Equal(expected, behind);
			var call = Assert.Single(executor.Calls);
			Assert.Equal<string>(["rev-list", "--count", "HEAD..@{u}"], call.Args);
			Assert.Equal<int>([128], call.SuccessExitCodes);
		}

		[Theory]
		[InlineData("https://github.com/user/repo.git", "https://github.com/user/repo.git")]
		[InlineData("", null)]
		[InlineData("   ", null)]
		public async Task GetRemoteUrlAsync_ConfiguredOrMissingOrigin_ReturnsUrlOrNull(string rawOutput, string? expected)
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			executor.EnqueueOutput(rawOutput);
			var service = new GitStatusService(executor, new FakeFileSystemService());

			// Act
			string? url = await service.GetRemoteUrlAsync(RepoPath);

			// Assert
			Assert.Equal(expected, url);
			var call = Assert.Single(executor.Calls);
			Assert.Equal(RepoPath, call.RepoPath);
			Assert.Equal<string>(["config", "--get", "remote.origin.url"], call.Args);
			Assert.Equal<int>([1], call.SuccessExitCodes);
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

		private sealed class FakeFileSystemService : IFileSystemService
		{
			public bool Exists { get; init; }
			public byte[] Bytes { get; init; } = [];
			public string Text { get; init; } = string.Empty;
			public string? LastCheckedFile { get; private set; }
			public int LastMaxBytesCount { get; private set; }

			public bool FileExists(string path)
			{
				LastCheckedFile = path;
				return Exists;
			}

			public Task<byte[]> ReadBytesAsync(string path, int maxCount)
			{
				LastMaxBytesCount = maxCount;
				return Task.FromResult(Bytes);
			}

			public Task<string> ReadAllTextAsync(string path) => Task.FromResult(Text);

			public bool DirectoryExists(string path) => throw new NotSupportedException();
			public Task CreateDirectoryAsync(string path) => throw new NotSupportedException();
			public Task<string[]> ReadAllLinesAsync(string path) => throw new NotSupportedException();
			public Task WriteAllTextAsync(string path, string content) => throw new NotSupportedException();
			public Task WriteAllTextAtomicAsync(string path, string content) => throw new NotSupportedException();
			public Task AppendAllTextAsync(string path, string content) => throw new NotSupportedException();
			public Task<IEnumerable<string>> GetFileSystemEntriesAsync(string path, string searchPattern, SearchOption searchOption) => throw new NotSupportedException();
			public Task<IEnumerable<string>> EnumerateFilesAsync(string dir, string pattern) => throw new NotSupportedException();
			public Task<long> GetFileSizeAsync(string path) => throw new NotSupportedException();
			public Task<DateTime> GetDirectoryLastAccessTimeUtcAsync(string path) => throw new NotSupportedException();
			public Task MoveDirectoryToRecycleBinAsync(string path) => throw new NotSupportedException();
			public Task DeleteFileAsync(string path) => throw new NotSupportedException();
		}
	}
}
