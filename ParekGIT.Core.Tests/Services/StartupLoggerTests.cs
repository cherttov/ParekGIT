using System.Text;
using ParekGIT.Core.Services;

namespace ParekGIT.Core.Tests.Services
{
	public class StartupLoggerTests
	{
		// Public tests
		[Fact]
		public void LogFatal_MessageAndException_WritesErrorEntryToStartupLogFile()
		{
			// Arrange
			var paths = new AppDataPaths();
			string logDir = paths.GetLogDirectory();
			string? parentDir = Path.GetDirectoryName(logDir);
			bool parentDirExisted = parentDir != null && Directory.Exists(parentDir);
			bool logDirExisted = Directory.Exists(logDir);
			string logFile = Path.Combine(logDir, $"parekgit-{DateTime.UtcNow:yyyy-MM-dd}.log");
			bool logFileExisted = File.Exists(logFile);
			long originalLength = logFileExisted ? new FileInfo(logFile).Length : 0;
			string marker = $"Startup fatal crash {Guid.NewGuid():N}";
			var exception = new ApplicationException("Unhandled bootstrap failure");

			try
			{
				// Act
				StartupLogger.LogFatal(marker, exception);

				// Assert
				Assert.True(File.Exists(logFile));
				string appendedText = ReadTextFromOffset(logFile, originalLength);
				Assert.Contains($"[ERROR] {marker}", appendedText);
				Assert.Contains(nameof(ApplicationException), appendedText);
				Assert.Contains("Unhandled bootstrap failure", appendedText);
			}
			finally
			{
				RestoreLogState(parentDir, parentDirExisted, logDir, logDirExisted, logFile, logFileExisted, originalLength);
			}
		}

		// Private helpers
		private static string ReadTextFromOffset(string filePath, long offset)
		{
			using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			stream.Seek(offset, SeekOrigin.Begin);
			using var reader = new StreamReader(stream, Encoding.UTF8);
			return reader.ReadToEnd();
		}

		private static void RestoreLogState(
			string? parentDir,
			bool parentDirExisted,
			string logDir,
			bool logDirExisted,
			string logFile,
			bool logFileExisted,
			long originalLength)
		{
			try
			{
				if (logFileExisted && File.Exists(logFile))
				{
					using var stream = new FileStream(logFile, FileMode.Open, FileAccess.Write);
					stream.SetLength(originalLength);
				}
				else if (!logFileExisted && File.Exists(logFile))
				{
					File.Delete(logFile);
				}

				if (!logDirExisted && Directory.Exists(logDir) && !Directory.EnumerateFileSystemEntries(logDir).Any())
					Directory.Delete(logDir);

				if (!parentDirExisted && parentDir != null && Directory.Exists(parentDir) && !Directory.EnumerateFileSystemEntries(parentDir).Any())
					Directory.Delete(parentDir);
			}
			catch
			{
			}
		}
	}
}
