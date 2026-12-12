using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Services;

namespace ParekGIT.Core.Tests.Services
{
	public class FileLoggerTests
	{
		// Public tests
		[Fact]
		public void Constructor_MissingLogDirectory_CreatesDirectory()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			string logDir = Path.Combine(tempDir.Path, "nested", "logs");
			var paths = new FakeAppDataPaths(logDir);

			// Act
			_ = new FileLogger(paths);

			// Assert
			Assert.True(Directory.Exists(logDir));
		}

		[Fact]
		public void Constructor_InvalidLogDirectoryPath_DoesNotThrow()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			string blockingFile = Path.Combine(tempDir.Path, "blocker.txt");
			File.WriteAllText(blockingFile, "not a directory");
			string invalidLogDir = Path.Combine(blockingFile, "logs");
			var paths = new FakeAppDataPaths(invalidLogDir);

			// Act
			var exception = Record.Exception(() => new FileLogger(paths));

			// Assert
			Assert.Null(exception);
		}

		[Fact]
		public async Task LogInfoAsync_Message_WritesFormattedInfoEntryWithSeparator()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var logger = new FileLogger(new FakeAppDataPaths(tempDir.Path));

			// Act
			await logger.LogInfoAsync("Repository opened");

			// Assert
			string logContent = await ReadSingleLogFileAsync(tempDir.Path);
			Assert.Contains("[INFO] Repository opened", logContent);
			Assert.Contains(new string('-', 80), logContent);
		}

		[Fact]
		public async Task LogWarningAsync_Message_WritesFormattedWarningEntry()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var logger = new FileLogger(new FakeAppDataPaths(tempDir.Path));

			// Act
			await logger.LogWarningAsync("Slow git command detected");

			// Assert
			string logContent = await ReadSingleLogFileAsync(tempDir.Path);
			Assert.Contains("[WARNING] Slow git command detected", logContent);
			Assert.Contains(new string('-', 80), logContent);
		}

		[Fact]
		public async Task LogErrorAsync_WithoutException_WritesErrorEntryWithoutExceptionDetails()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var logger = new FileLogger(new FakeAppDataPaths(tempDir.Path));

			// Act
			await logger.LogErrorAsync("Failed to fetch remote");

			// Assert
			string logContent = await ReadSingleLogFileAsync(tempDir.Path);
			Assert.Contains("[ERROR] Failed to fetch remote", logContent);
			Assert.DoesNotContain("Exception", logContent);
			Assert.Contains(new string('-', 80), logContent);
		}

		[Fact]
		public async Task LogErrorAsync_WithException_IncludesExceptionDetails()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var logger = new FileLogger(new FakeAppDataPaths(tempDir.Path));
			var exception = new InvalidOperationException("Merge conflict encountered");

			// Act
			await logger.LogErrorAsync("Merge failed", exception);

			// Assert
			string logContent = await ReadSingleLogFileAsync(tempDir.Path);
			Assert.Contains("[ERROR] Merge failed", logContent);
			Assert.Contains(nameof(InvalidOperationException), logContent);
			Assert.Contains("Merge conflict encountered", logContent);
		}

		[Fact]
		public async Task MultipleLogCalls_SequentialWrites_AppendsAllEntriesToSameFile()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var logger = new FileLogger(new FakeAppDataPaths(tempDir.Path));

			// Act
			await logger.LogInfoAsync("First message");
			await logger.LogWarningAsync("Second message");
			await logger.LogErrorAsync("Third message");

			// Assert
			string logContent = await ReadSingleLogFileAsync(tempDir.Path);
			int firstIndex = logContent.IndexOf("[INFO] First message", StringComparison.Ordinal);
			int secondIndex = logContent.IndexOf("[WARNING] Second message", StringComparison.Ordinal);
			int thirdIndex = logContent.IndexOf("[ERROR] Third message", StringComparison.Ordinal);
			Assert.True(firstIndex >= 0);
			Assert.True(secondIndex > firstIndex);
			Assert.True(thirdIndex > secondIndex);
		}

		[Fact]
		public async Task LogInfoAsync_ExistingLogExceedsMaxSize_RotatesToBackupAndWritesNewLogFile()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var logger = new FileLogger(new FakeAppDataPaths(tempDir.Path));
			DateTime now = DateTime.UtcNow;
			string logFile = Path.Combine(tempDir.Path, $"parekgit-{now:yyyy-MM-dd}.log");
			await using (var stream = new FileStream(logFile, FileMode.Create, FileAccess.Write))
			{
				stream.SetLength(5 * 1024 * 1024 + 1);
			}

			// Act
			await logger.LogInfoAsync("Fresh entry after rotation");

			// Assert
			string[] backupFiles = Directory.GetFiles(tempDir.Path, "parekgit-*.bak");
			string backupFile = Assert.Single(backupFiles);
			Assert.True(new FileInfo(backupFile).Length > 5 * 1024 * 1024);

			string activeLogContent = await ReadSingleLogFileAsync(tempDir.Path);
			Assert.Contains("[INFO] Fresh entry after rotation", activeLogContent);
		}

		[Fact]
		public async Task LogInfoAsync_UnwritableLogDirectory_SwallowsExceptionWithoutThrowing()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			string blockingFile = Path.Combine(tempDir.Path, "not-a-dir");
			await File.WriteAllTextAsync(blockingFile, "content", TestContext.Current.CancellationToken);
			var logger = new FileLogger(new FakeAppDataPaths(blockingFile));

			// Act
			var exception = await Record.ExceptionAsync(() => logger.LogInfoAsync("Should not throw"));

			// Assert
			Assert.Null(exception);
		}

		// Private helpers
		private static async Task<string> ReadSingleLogFileAsync(string logDirectory)
		{
			string[] files = Directory.GetFiles(logDirectory, "parekgit-*.log");
			string logFile = Assert.Single(files);
			return await File.ReadAllTextAsync(logFile, TestContext.Current.CancellationToken);
		}

		private sealed class FakeAppDataPaths(string logDirectory) : IAppDataPaths
		{
			public string GetLogDirectory() => logDirectory;
			public string GetConfigDirectory() => throw new NotSupportedException();
			public string GetDatabaseDirectory() => throw new NotSupportedException();
			public string GetSettingsDirectory() => throw new NotSupportedException();
			public string GetThemesDirectory() => throw new NotSupportedException();
			public IEnumerable<string> GetAllDirectories() => throw new NotSupportedException();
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
