using ParekGIT.Core.Helpers;
using ParekGIT.Core.Interfaces;
using Timer = System.Timers.Timer;

namespace ParekGIT.Core.Services
{
	internal sealed class RepositoryWatcher : IRepositoryWatcher
	{
		private readonly ILogger _logger;
		private FileSystemWatcher? _watcher;
		private readonly Timer _debounceTimer;
		private string _currentRepoPath = string.Empty;

		public event EventHandler<string>? OnFilesChanged;

		// Constructor
		public RepositoryWatcher(ILogger logger)
		{
			_logger = logger;
			_debounceTimer = new Timer(500);
			_debounceTimer.AutoReset = false;
			_debounceTimer.Elapsed += (sender, e) => TimerElapsed();
		}

		public void Dispose()
		{
			if (_watcher != null)
			{
				_watcher.EnableRaisingEvents = false;
				_watcher.Dispose();
			}

			_debounceTimer?.Dispose();
		}

		// Public methods
		public void WatchRepository(string repoPath)
		{
			StopWatching();
			_currentRepoPath = repoPath;

			_watcher = new FileSystemWatcher(repoPath)
			{
				IncludeSubdirectories = true,
				NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName
			};

			// Event handlers
			_watcher.Changed += OnFileActivity;
			_watcher.Created += OnFileActivity;
			_watcher.Deleted += OnFileActivity;
			_watcher.Renamed += OnFileActivity;
			_watcher.Error += OnWatcherError;
			_watcher.EnableRaisingEvents = true;
		}

		public void StopWatching()
		{
			_debounceTimer.Stop();
			_currentRepoPath = string.Empty;

			if (_watcher != null)
			{
				_watcher.EnableRaisingEvents = false;
				_watcher.Changed -= OnFileActivity;
				_watcher.Created -= OnFileActivity;
				_watcher.Deleted -= OnFileActivity;
				_watcher.Renamed -= OnFileActivity;
				_watcher.Error -= OnWatcherError;
				_watcher.Dispose();
				_watcher = null;
			}
		}

		// Private methods
		private void OnFileActivity(object sender, FileSystemEventArgs e)
		{
			if (e.FullPath.Contains($"{Path.DirectorySeparatorChar}.git", PathHelper.Comparison)) return;

			_debounceTimer.Stop();
			_debounceTimer.Start();
		}

		private void OnWatcherError(object sender, ErrorEventArgs e)
		{
			_ = _logger.LogWarningAsync($"FileSystemWatcher error on '{_currentRepoPath}' (likely buffer overflow)");

			if (!string.IsNullOrEmpty(_currentRepoPath))
				WatchRepository(_currentRepoPath);
		}

		private void TimerElapsed()
		{
			string repoPath = _currentRepoPath;
			if (!string.IsNullOrEmpty(repoPath))
				OnFilesChanged?.Invoke(this, repoPath);
		}
	}
}
