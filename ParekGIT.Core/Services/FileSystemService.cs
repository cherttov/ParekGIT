using CliWrap;
using Microsoft.VisualBasic.FileIO;
using SearchOption = System.IO.SearchOption;
using ParekGIT.Core.Interfaces;

namespace ParekGIT.Core.Services
{
	internal sealed class FileSystemService : IFileSystemService
	{
		private readonly ILogger _logger;

		// Constructor
		public FileSystemService(ILogger logger)
		{
			_logger = logger;
		}

		// ======================== Exist ========================
		public bool FileExists(string path) => File.Exists(path);

		public bool DirectoryExists(string path) => Directory.Exists(path);

		// Create
		public Task CreateDirectoryAsync(string path)
		{
			Directory.CreateDirectory(path);

			return Task.CompletedTask;
		}

		// ======================== Read ========================
		public Task<string> ReadAllTextAsync(string path) => File.ReadAllTextAsync(path);

		public Task<string[]> ReadAllLinesAsync(string path) => File.ReadAllLinesAsync(path);

		public async Task<byte[]> ReadBytesAsync(string path, int maxCount)
		{
			byte[] buffer = new byte[maxCount];
			await using var fs = File.OpenRead(path);
			int read = await fs.ReadAsync(buffer);
			return buffer[..read];
		}

		// ======================== Write ========================
		public Task WriteAllTextAsync(string path, string content) => File.WriteAllTextAsync(path, content);

		public async Task WriteAllTextAtomicAsync(string path, string content)
		{
			string? dir = Path.GetDirectoryName(path);
			if (!string.IsNullOrEmpty(dir))
				Directory.CreateDirectory(dir);

			string tempPath = Path.Combine(dir ?? ".", $"{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
			try
			{
				await File.WriteAllTextAsync(tempPath, content);
				File.Move(tempPath, path, overwrite: true);
			}
			catch
			{
				if (File.Exists(tempPath))
					File.Delete(tempPath);
				throw;
			}
		}

		public Task AppendAllTextAsync(string path, string content) => File.AppendAllTextAsync(path, content);

		// ======================== Getters ========================
		public async Task<IEnumerable<string>> GetFileSystemEntriesAsync(string path, string searchPattern, SearchOption searchOption) =>
			await Task.Run(() => Directory.GetFileSystemEntries(path, searchPattern, searchOption));

		public async Task<IEnumerable<string>> EnumerateFilesAsync(string dir, string pattern) =>
			await Task.Run(() => Directory.EnumerateFiles(dir, pattern));

		public async Task<long> GetFileSizeAsync(string path) =>
			await Task.Run(() => new FileInfo(path).Length);

		public async Task<DateTime> GetDirectoryLastAccessTimeUtcAsync(string path) =>
			await Task.Run(() => Directory.GetLastAccessTimeUtc(path));

		// ======================== Delete/RecycleBin ========================
		public async Task MoveDirectoryToRecycleBinAsync(string path)
		{
			// Match OS and delete accordingly
			if (OperatingSystem.IsWindows())
			{
				await Task.Run(() =>
				{
					var directory = new DirectoryInfo(path);

					// Strip Read-Only attributes
					directory.Attributes = FileAttributes.Normal;
					foreach (var info in directory.GetFileSystemInfos("*", System.IO.SearchOption.AllDirectories))
					{
						try
						{
							info.Attributes = FileAttributes.Normal;
						}
						catch (UnauthorizedAccessException) { }
					}

					FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
				});
				
			}
			else if (OperatingSystem.IsMacOS())
			{
				string escapedPath = path.Replace("\\", "\\\\").Replace("\"", "\\\"");
				await Cli.Wrap("osascript")
					.WithArguments(["-e", $"tell application \"Finder\" to delete POSIX file \"{escapedPath}\""])
					.ExecuteAsync();
			}
			else if (OperatingSystem.IsLinux())
			{
				try
				{
					await Cli.Wrap("gio")
						.WithArguments(["trash", path])
						.ExecuteAsync();
				}
				catch (Exception ex)
				{
					await _logger.LogWarningAsync(
						$"'gio trash' unavailable when deleting '{path}'. ({ex.Message})"
					);
					throw new InvalidOperationException($"Failed to move directory to a recycle bin. 'gio trash' might be missing.", ex);
				}
			}
		}

		public Task DeleteFileAsync(string path)
		{
			File.Delete(path);
			return Task.CompletedTask;
		}
	}
}
