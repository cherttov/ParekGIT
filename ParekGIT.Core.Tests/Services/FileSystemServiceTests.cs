using System.Text;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Services;

namespace ParekGIT.Core.Tests.Services
{
	public class FileSystemServiceTests
	{
		// Public tests
		[Fact]
		public async Task FileExists_ExistingAndMissingFile_ReturnsExpectedBoolean()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string existingFile = Path.Combine(tempDir.Path, "sample.txt");
			string missingFile = Path.Combine(tempDir.Path, "missing.txt");
			await File.WriteAllTextAsync(existingFile, "hello", TestContext.Current.CancellationToken);

			// Act
			bool existsResult = service.FileExists(existingFile);
			bool missingResult = service.FileExists(missingFile);
			bool dirAsFileResult = service.FileExists(tempDir.Path);

			// Assert
			Assert.True(existsResult);
			Assert.False(missingResult);
			Assert.False(dirAsFileResult);
		}

		[Fact]
		public async Task DirectoryExists_ExistingAndMissingDirectory_ReturnsExpectedBoolean()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string missingDir = Path.Combine(tempDir.Path, "missing-dir");
			string filePath = Path.Combine(tempDir.Path, "file.txt");
			await File.WriteAllTextAsync(filePath, "hello", TestContext.Current.CancellationToken);

			// Act
			bool existsResult = service.DirectoryExists(tempDir.Path);
			bool missingResult = service.DirectoryExists(missingDir);
			bool fileAsDirResult = service.DirectoryExists(filePath);

			// Assert
			Assert.True(existsResult);
			Assert.False(missingResult);
			Assert.False(fileAsDirResult);
		}

		[Fact]
		public async Task CreateDirectoryAsync_NestedPath_CreatesAllDirectories()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string nestedPath = Path.Combine(tempDir.Path, "a", "b", "c");

			// Act
			await service.CreateDirectoryAsync(nestedPath);

			// Assert
			Assert.True(Directory.Exists(nestedPath));
		}

		[Fact]
		public async Task WriteAllTextAsyncAndReadAllTextAsync_TextContent_RoundTripsContent()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string filePath = Path.Combine(tempDir.Path, "notes.txt");
			const string expected = "Line 1\nLine 2\nUnicode: Čau";

			// Act
			await service.WriteAllTextAsync(filePath, expected);
			string actual = await service.ReadAllTextAsync(filePath);

			// Assert
			Assert.Equal(expected, actual);
		}

		[Fact]
		public async Task ReadAllLinesAsync_MultiLineFile_ReturnsIndividualLines()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string filePath = Path.Combine(tempDir.Path, "lines.txt");
			await File.WriteAllTextAsync(filePath, "alpha\r\nbeta\ngamma", TestContext.Current.CancellationToken);

			// Act
			string[] lines = await service.ReadAllLinesAsync(filePath);

			// Assert
			Assert.Equal(["alpha", "beta", "gamma"], lines);
		}

		[Fact]
		public async Task ReadBytesAsync_MaxCountSmallerThanFile_ReturnsTruncatedBytePrefix()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string filePath = Path.Combine(tempDir.Path, "bytes.bin");
			await File.WriteAllBytesAsync(filePath, [10, 20, 30, 40, 50], TestContext.Current.CancellationToken);

			// Act
			byte[] result = await service.ReadBytesAsync(filePath, maxCount: 3);

			// Assert
			Assert.Equal([10, 20, 30], result);
		}

		[Fact]
		public async Task ReadBytesAsync_MaxCountLargerThanFile_ReturnsExactFileBytes()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string filePath = Path.Combine(tempDir.Path, "short.bin");
			await File.WriteAllBytesAsync(filePath, [1, 2, 3], TestContext.Current.CancellationToken);

			// Act
			byte[] result = await service.ReadBytesAsync(filePath, maxCount: 1024);

			// Assert
			Assert.Equal([1, 2, 3], result);
		}

		[Fact]
		public async Task WriteAllTextAtomicAsync_MissingDirectoryAndOverwrite_CreatesParentOverwritesAndCleansTempFiles()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string targetDir = Path.Combine(tempDir.Path, "config");
			string filePath = Path.Combine(targetDir, "settings.json");

			// Act
			await service.WriteAllTextAtomicAsync(filePath, "initial");
			await service.WriteAllTextAtomicAsync(filePath, "updated");

			// Assert
			Assert.Equal("updated", await File.ReadAllTextAsync(filePath, TestContext.Current.CancellationToken));
			Assert.Empty(Directory.GetFiles(targetDir, "*.tmp"));
		}

		[Fact]
		public async Task WriteAllTextAtomicAsync_MoveFailsBecauseTargetIsDirectory_DeletesTempFileAndRethrows()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string directoryCollisionPath = Path.Combine(tempDir.Path, "collision");
			Directory.CreateDirectory(directoryCollisionPath);

			// Act
			Func<Task> act = () => service.WriteAllTextAtomicAsync(directoryCollisionPath, "content");

			// Assert
			await Assert.ThrowsAnyAsync<Exception>(act);
			Assert.Empty(Directory.GetFiles(tempDir.Path, "*.tmp"));
		}

		[Fact]
		public async Task AppendAllTextAsync_ExistingFile_AppendsContentInOrder()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string filePath = Path.Combine(tempDir.Path, "append.txt");

			// Act
			await service.AppendAllTextAsync(filePath, "first;");
			await service.AppendAllTextAsync(filePath, "second");

			// Assert
			Assert.Equal("first;second", await File.ReadAllTextAsync(filePath, TestContext.Current.CancellationToken));
		}

		[Fact]
		public async Task GetFileSystemEntriesAsync_WithSearchOption_ReturnsMatchingEntries()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string subDir = Path.Combine(tempDir.Path, "sub");
			Directory.CreateDirectory(subDir);
			string rootFile = Path.Combine(tempDir.Path, "root.txt");
			string nestedFile = Path.Combine(subDir, "nested.txt");
			await File.WriteAllTextAsync(rootFile, "a", TestContext.Current.CancellationToken);
			await File.WriteAllTextAsync(nestedFile, "b", TestContext.Current.CancellationToken);

			// Act
			var topOnly = (await service.GetFileSystemEntriesAsync(tempDir.Path, "*", SearchOption.TopDirectoryOnly)).ToList();
			var recursiveTxt = (await service.GetFileSystemEntriesAsync(tempDir.Path, "*.txt", SearchOption.AllDirectories)).ToList();

			// Assert
			Assert.Equal(2, topOnly.Count);
			Assert.Contains(subDir, topOnly);
			Assert.Contains(rootFile, topOnly);
			Assert.Equal(2, recursiveTxt.Count);
			Assert.Contains(rootFile, recursiveTxt);
			Assert.Contains(nestedFile, recursiveTxt);
		}

		[Fact]
		public async Task EnumerateFilesAsync_PatternFilter_ReturnsOnlyMatchingFiles()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string jsonFile = Path.Combine(tempDir.Path, "theme.json");
			string txtFile = Path.Combine(tempDir.Path, "readme.txt");
			await File.WriteAllTextAsync(jsonFile, "{}", TestContext.Current.CancellationToken);
			await File.WriteAllTextAsync(txtFile, "text", TestContext.Current.CancellationToken);

			// Act
			var files = (await service.EnumerateFilesAsync(tempDir.Path, "*.json")).ToList();

			// Assert
			string single = Assert.Single(files);
			Assert.Equal(jsonFile, single);
		}

		[Fact]
		public async Task GetFileSizeAsync_KnownBytePayload_ReturnsExactByteLength()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string filePath = Path.Combine(tempDir.Path, "sized.bin");
			byte[] payload = Encoding.UTF8.GetBytes("123456789012345");
			await File.WriteAllBytesAsync(filePath, payload, TestContext.Current.CancellationToken);

			// Act
			long size = await service.GetFileSizeAsync(filePath);

			// Assert
			Assert.Equal(15L, size);
		}

		[Fact]
		public async Task GetDirectoryLastAccessTimeUtcAsync_ExistingDirectory_ReturnsExpectedUtcTimestamp()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			var expectedUtc = new DateTime(2026, 6, 15, 10, 30, 0, DateTimeKind.Utc);
			Directory.SetLastAccessTimeUtc(tempDir.Path, expectedUtc);

			// Act
			DateTime actualUtc = await service.GetDirectoryLastAccessTimeUtcAsync(tempDir.Path);

			// Assert
			Assert.Equal(expectedUtc, actualUtc);
		}

		[Fact]
		public async Task DeleteFileAsync_ExistingFile_RemovesFileFromDisk()
		{
			// Arrange
			using var tempDir = new TempDirectory();
			var service = new FileSystemService(new FakeLogger());
			string filePath = Path.Combine(tempDir.Path, "delete-me.txt");
			await File.WriteAllTextAsync(filePath, "temporary", TestContext.Current.CancellationToken);

			// Act
			await service.DeleteFileAsync(filePath);

			// Assert
			Assert.False(File.Exists(filePath));
		}

		// Private helpers
		private sealed class FakeLogger : ILogger
		{
			public Task LogErrorAsync(string message, Exception? exception = null) => Task.CompletedTask;
			public Task LogWarningAsync(string message) => Task.CompletedTask;
			public Task LogInfoAsync(string message) => Task.CompletedTask;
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
