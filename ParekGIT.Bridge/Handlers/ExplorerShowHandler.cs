using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces;
using System.Diagnostics;
using System.Text.Json;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ExplorerShowHandler : IMessageHandler
	{
		private readonly IFileSystemService _fileSystem;
		private readonly IAppDataPaths _appDataPaths;

		public string Action => "EXPLORER_SHOW";

		// Constructor
		public ExplorerShowHandler(IFileSystemService fileSystem, IAppDataPaths appDataPaths)
		{
			_fileSystem = fileSystem;
			_appDataPaths = appDataPaths;
		}

		public Task ExecuteAsync(JsonElement payload)
		{
			string rawPath = payload.GetRequiredString("path");
			if (string.IsNullOrEmpty(rawPath)) return Task.CompletedTask;

			string? specialDir = rawPath switch
			{
				"%APP_DATA%" => _appDataPaths.GetLogDirectory(),
				"%THEMES%" => _appDataPaths.GetThemesDirectory(),
				_ => null
			};

			if (specialDir is not null)
			{
				if (!_fileSystem.DirectoryExists(specialDir))
					throw new Exception("Couldn't resolve the path of ParekGIT special directory.");

				rawPath = specialDir;
			}

			string normalizedPath = Path.GetFullPath(rawPath);
			if (!_fileSystem.DirectoryExists(normalizedPath)) return Task.CompletedTask;

			if (OperatingSystem.IsLinux())
				Process.Start("xdg-open", normalizedPath);
			else
				Process.Start(new ProcessStartInfo { FileName = normalizedPath, UseShellExecute = true });

			return Task.CompletedTask;
		}
	}
}
