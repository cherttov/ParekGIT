using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Services;

namespace ParekGIT.Core.Tests.Services
{
	public class RepositoryWatcherTests
	{
		// Public tests
		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("   ")]
		public void WatchRepository_NullOrWhitespacePath_DoesNotCheckFileSystemOrThrow(string? repoPath)
		{
			// Arrange
			var fileSystem = new FakeFileSystemService(directoryExists: true);
			using var watcher = new RepositoryWatcher(new FakeLogger(), fileSystem);

			// Act
			watcher.WatchRepository(repoPath!);

			// Assert
			Assert.Null(fileSystem.LastCheckedDirectory);
		}

		[Fact]
		public void WatchRepository_DirectoryDoesNotExist_ChecksDirectoryAndDoesNotStartWatcher()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService(directoryExists: false);
			using var watcher = new RepositoryWatcher(new FakeLogger(), fileSystem);
			const string missingPath = @"C:\NonExistent\Repo";

			// Act
			watcher.WatchRepository(missingPath);

			// Assert
			Assert.Equal(missingPath, fileSystem.LastCheckedDirectory);
		}

		[Fact]
		public async Task WatchRepository_WorkingTreeFileCreated_RaisesDebouncedOnFilesChangedWithRepoPath()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var fileSystem = new FakeFileSystemService(directoryExists: true);
			using var watcher = new RepositoryWatcher(new FakeLogger(), fileSystem);
			var changedSource = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
			watcher.OnFilesChanged += (_, path) => changedSource.TrySetResult(path);
			watcher.WatchRepository(tempDir.Path);

			// Act
			await File.WriteAllTextAsync(Path.Combine(tempDir.Path, "Program.cs"), "class Program {}", TestContext.Current.CancellationToken);
			string notifiedPath = await changedSource.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

			// Assert
			Assert.Equal(tempDir.Path, notifiedPath);
		}

		[Fact]
		public async Task WatchRepository_ChangesInsideGitDirectory_IgnoresGitInternalEvents()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			string gitDir = Path.Combine(tempDir.Path, ".git");
			Directory.CreateDirectory(gitDir);
			var fileSystem = new FakeFileSystemService(directoryExists: true);
			using var watcher = new RepositoryWatcher(new FakeLogger(), fileSystem);
			int notificationCount = 0;
			watcher.OnFilesChanged += (_, _) => Interlocked.Increment(ref notificationCount);
			watcher.WatchRepository(tempDir.Path);

			// Act
			await File.WriteAllTextAsync(Path.Combine(gitDir, "HEAD"), "ref: refs/heads/main", TestContext.Current.CancellationToken);
			await File.WriteAllTextAsync(Path.Combine(gitDir, "index"), "index-bytes", TestContext.Current.CancellationToken);
			await Task.Delay(750, TestContext.Current.CancellationToken);

			// Assert
			Assert.Equal(0, Volatile.Read(ref notificationCount));
		}

		[Fact]
		public async Task StopWatching_ActiveWatcher_StopsEmittingNotifications()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var fileSystem = new FakeFileSystemService(directoryExists: true);
			using var watcher = new RepositoryWatcher(new FakeLogger(), fileSystem);
			int notificationCount = 0;
			watcher.OnFilesChanged += (_, _) => Interlocked.Increment(ref notificationCount);
			watcher.WatchRepository(tempDir.Path);

			// Act
			watcher.StopWatching();
			await File.WriteAllTextAsync(Path.Combine(tempDir.Path, "after-stop.txt"), "ignored", TestContext.Current.CancellationToken);
			await Task.Delay(750, TestContext.Current.CancellationToken);

			// Assert
			Assert.Equal(0, Volatile.Read(ref notificationCount));
		}

		[Fact]
		public async Task StopWatching_NonMatchingRepoPath_ContinuesWatchingCurrentRepository()
		{
			// Arrange
			using var currentRepo = new TempDirectory();
			using var otherRepo = new TempDirectory();
			var fileSystem = new FakeFileSystemService(directoryExists: true);
			using var watcher = new RepositoryWatcher(new FakeLogger(), fileSystem);
			var changedSource = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
			watcher.OnFilesChanged += (_, path) => changedSource.TrySetResult(path);
			watcher.WatchRepository(currentRepo.Path);

			// Act
			watcher.StopWatching(otherRepo.Path);
			await File.WriteAllTextAsync(Path.Combine(currentRepo.Path, "still-watched.txt"), "active", TestContext.Current.CancellationToken);
			string notifiedPath = await changedSource.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

			// Assert
			Assert.Equal(currentRepo.Path, notifiedPath);
		}

		[Fact]
		public async Task StopWatching_MatchingRepoPath_StopsEmittingNotifications()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var fileSystem = new FakeFileSystemService(directoryExists: true);
			using var watcher = new RepositoryWatcher(new FakeLogger(), fileSystem);
			int notificationCount = 0;
			watcher.OnFilesChanged += (_, _) => Interlocked.Increment(ref notificationCount);
			watcher.WatchRepository(tempDir.Path);

			// Act
			watcher.StopWatching(tempDir.Path);
			await File.WriteAllTextAsync(Path.Combine(tempDir.Path, "stopped.txt"), "ignored", TestContext.Current.CancellationToken);
			await Task.Delay(750, TestContext.Current.CancellationToken);

			// Assert
			Assert.Equal(0, Volatile.Read(ref notificationCount));
		}

		[Fact]
		public async Task WatchRepository_SwitchToSecondRepository_UnsubscribesFirstAndNotifiesOnlyForSecond()
		{
			// Arrange
			using var firstRepo = new TempDirectory();
			using var secondRepo = new TempDirectory();
			var fileSystem = new FakeFileSystemService(directoryExists: true);
			using var watcher = new RepositoryWatcher(new FakeLogger(), fileSystem);
			var notifications = new List<string>();
			var secondRepoNotified = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
			watcher.OnFilesChanged += (_, path) =>
			{
				lock (notifications)
				{
					notifications.Add(path);
				}
				if (path == secondRepo.Path)
					secondRepoNotified.TrySetResult(path);
			};
			watcher.WatchRepository(firstRepo.Path);

			// Act
			watcher.WatchRepository(secondRepo.Path);
			await File.WriteAllTextAsync(Path.Combine(firstRepo.Path, "old.txt"), "old", TestContext.Current.CancellationToken);
			await File.WriteAllTextAsync(Path.Combine(secondRepo.Path, "new.txt"), "new", TestContext.Current.CancellationToken);
			await secondRepoNotified.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

			// Assert
			lock (notifications)
			{
				Assert.DoesNotContain(firstRepo.Path, notifications);
				Assert.Contains(secondRepo.Path, notifications);
			}
		}

		[Fact]
		public void Dispose_CalledMultipleTimesAndFollowedByOperations_IsIdempotentAndNoOp()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var fileSystem = new FakeFileSystemService(directoryExists: true);
			var watcher = new RepositoryWatcher(new FakeLogger(), fileSystem);
			watcher.WatchRepository(tempDir.Path);
			fileSystem.ResetLastCheckedDirectory();

			// Act
			watcher.Dispose();
			var secondDispose = Record.Exception(watcher.Dispose);
			var watchAfterDispose = Record.Exception(() => watcher.WatchRepository(tempDir.Path));
			var stopAfterDispose = Record.Exception(watcher.StopWatching);
			var stopPathAfterDispose = Record.Exception(() => watcher.StopWatching(tempDir.Path));

			// Assert
			Assert.Null(secondDispose);
			Assert.Null(watchAfterDispose);
			Assert.Null(stopAfterDispose);
			Assert.Null(stopPathAfterDispose);
			Assert.Null(fileSystem.LastCheckedDirectory);
		}

		// Private helpers
		private sealed class FakeLogger : ILogger
		{
			public Task LogErrorAsync(string message, Exception? exception = null) => Task.CompletedTask;
			public Task LogWarningAsync(string message) => Task.CompletedTask;
			public Task LogInfoAsync(string message) => Task.CompletedTask;
		}

		private sealed class FakeFileSystemService(bool directoryExists) : IFileSystemService
		{
			public string? LastCheckedDirectory { get; private set; }

			public void ResetLastCheckedDirectory() => LastCheckedDirectory = null;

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

		private sealed class TempDirectory : IDisposable
		{
			public string Path { get; } = System.IO.Path.Combine(
				System.IO.Path.GetTempPath(),
				"ParekGIT.Tests",
				Guid.NewGuid().ToString("N")
			);

			public TempDirectory()
			{
				Directory.CreateDirectory(Path);
			}

			public void Dispose()
			{
				try
				{
					if (Directory.Exists(Path))
						Directory.Delete(Path, recursive: true);
				}
				catch
				{
				}
			}
		}
	}
}
