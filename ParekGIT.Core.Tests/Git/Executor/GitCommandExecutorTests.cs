using ParekGIT.Core.Git.Executor;
using ParekGIT.Core.Interfaces;

namespace ParekGIT.Core.Tests.Git.Executor
{
	public class GitCommandExecutorTests
	{
		// Public tests
		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("   ")]
		public async Task ExecuteAsync_NullOrWhitespaceRepoPath_FallsBackToCurrentDirectory(string? repoPath)
		{
			// Arrange
			var fileSystem = new FakeFileSystemService(false);
			var executor = new GitCommandExecutor(fileSystem);

			// Act
			Func<Task> act = () => executor.ExecuteAsync(repoPath, ["--version"]);

			// Assert
			await Assert.ThrowsAsync<DirectoryNotFoundException>(act);
			Assert.Equal(Environment.CurrentDirectory, fileSystem.LastCheckedDirectory);
		}

		[Fact]
		public async Task ExecuteAsync_DirectoryDoesNotExist_ThrowsDirectoryNotFoundException()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService(false);
			var executor = new GitCommandExecutor(fileSystem);

			// Act
			Func<Task> act = () => executor.ExecuteAsync(@"C:\non-existent-repo", ["--version"]);

			// Assert
			await Assert.ThrowsAsync<DirectoryNotFoundException>(act);
		}

		[Fact]
		public async Task ExecuteAsync_ValidCommand_ReturnsTrimmedOutput()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService(true);
			var executor = new GitCommandExecutor(fileSystem);

			// Act
			string output = await executor.ExecuteAsync(Environment.CurrentDirectory, ["--version"]);

			// Assert
			Assert.StartsWith("git version", output);
			Assert.False(output.EndsWith('\n') || output.EndsWith('\r'));
		}

		[Fact]
		public async Task ExecuteAsync_UnexpectedExitCode_ThrowsInvalidOperationException()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService(true);
			var executor = new GitCommandExecutor(fileSystem);

			// Act
			Func<Task> act = () => executor.ExecuteAsync(Environment.CurrentDirectory, ["config", "--get", "parekgit.nonexistent.key"]);

			// Assert
			await Assert.ThrowsAsync<InvalidOperationException>(act);
		}

		[Fact]
		public async Task ExecuteAsync_AllowedNonZeroExitCode_ReturnsOutputWithoutThrowing()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService(true);
			var executor = new GitCommandExecutor(fileSystem);

			// Act
			string output = await executor.ExecuteAsync(Environment.CurrentDirectory, ["config", "--get", "parekgit.nonexistent.key"], 1);

			// Assert
			Assert.Equal(string.Empty, output);
		}

		[Fact]
		public async Task ExecuteAsync_CancelledToken_ThrowsOperationCanceledException()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService(true);
			var executor = new GitCommandExecutor(fileSystem);
			using var cts = new CancellationTokenSource();
			cts.Cancel();

			// Act
			Func<Task> act = () => executor.ExecuteAsync(Environment.CurrentDirectory, ["--version"], cts.Token);

			// Assert
			await Assert.ThrowsAnyAsync<OperationCanceledException>(act);
		}

		// Private helpers
		private sealed class FakeFileSystemService(bool directoryExists) : IFileSystemService
		{
			public string? LastCheckedDirectory { get; private set; }

			public bool DirectoryExists(string path)
			{
				LastCheckedDirectory = path;
				return directoryExists;
			}
			public bool FileExists(string path) => throw new NotSupportedException();
			public Task CreateDirectoryAsync(string path) => throw new NotSupportedException();
			public Task<string> ReadAllTextAsync(string path) => throw new NotSupportedException();
			public Task<string[]> ReadAllLinesAsync(string path) => throw new NotSupportedException();
			public Task<byte[]> ReadBytesAsync(string path, int maxCount) => throw new NotSupportedException();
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
