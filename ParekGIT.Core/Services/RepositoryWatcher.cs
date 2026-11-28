using ParekGIT.Core.Helpers;
using ParekGIT.Core.Interfaces;
using Timer = System.Timers.Timer;

namespace ParekGIT.Core.Services
{
	internal sealed class RepositoryWatcher : IRepositoryWatcher
	{
		private readonly ILogger _logger;
		private readonly IFileSystemService _fileSystem;
		private readonly Lock _syncLock = new();
		private readonly Timer _debounceTimer;

		private FileSystemWatcher? _watcher;
		private string _currentRepoPath = string.Empty;
		private bool _disposed;

		public event EventHandler<string>? OnFilesChanged;

		// Constructor
		public RepositoryWatcher(ILogger logger, IFileSystemService fileSystem)
		{
			_logger = logger;
			_fileSystem = fileSystem;

			_debounceTimer = new Timer(500);
			_debounceTimer.AutoReset = false;
			_debounceTimer.Elapsed += (sender, e) => TimerElapsed();
		}

		public void Dispose()
		{
			lock (_syncLock)
			{
				if (_disposed)
					return;
				_disposed = true;

				StopWatcherInternal();
				_debounceTimer.Dispose();
			}
		}

		// Public methods
		public void WatchRepository(string repoPath)
		{
			lock (_syncLock)
			{
				if (_disposed)
					return;

				StopWatcherInternal();

				if (string.IsNullOrWhiteSpace(repoPath) || !_fileSystem.DirectoryExists(repoPath))
					return;

				StartWatcherInternal(repoPath);
			}
		}

		public void StopWatching()
		{
			lock (_syncLock)
			{
				if (_disposed)
					return;

				StopWatcherInternal();
			}
		}

		public void StopWatching(string repoPath)
		{
			lock (_syncLock)
			{
				if (_disposed || !PathHelper.AreEqual(_currentRepoPath, repoPath))
					return;

				StopWatcherInternal();
			}
		}

		// Private methods
		private void StartWatcherInternal(string repoPath)
		{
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

		private void StopWatcherInternal()
		{
			if (!_disposed)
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

		private void OnFileActivity(object sender, FileSystemEventArgs e)
		{
			if (IsInsideGitDirectory(e.FullPath))
				return;

			lock (_syncLock)
			{
				if (_disposed || !ReferenceEquals(sender, _watcher) || string.IsNullOrEmpty(_currentRepoPath))
					return;

				_debounceTimer.Stop();
				_debounceTimer.Start();
			}
		}

		private void OnWatcherError(object sender, ErrorEventArgs e)
		{
			string repoPath;
			lock (_syncLock)
			{
				if (_disposed || !ReferenceEquals(sender, _watcher) || string.IsNullOrEmpty(_currentRepoPath))
					return;

				repoPath = _currentRepoPath;
				StopWatcherInternal();

				if (Directory.Exists(repoPath))
					StartWatcherInternal(repoPath);
			}

			_ = _logger.LogWarningAsync($"FileSystemWatcher error on '{repoPath}': {e.GetException().Message}");
		}

		private void TimerElapsed()
		{
			string repoPath;
			lock (_syncLock)
			{
				if (_disposed || string.IsNullOrEmpty(_currentRepoPath))
					return;

				repoPath = _currentRepoPath;
			}

			OnFilesChanged?.Invoke(this, repoPath);
		}

		// Private helpers
		private static bool IsInsideGitDirectory(string fullPath)
		{
			string gitSegment = $"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}";
			string gitSuffix = $"{Path.DirectorySeparatorChar}.git";
			return fullPath.Contains(gitSegment, PathHelper.Comparison) || fullPath.EndsWith(gitSuffix, PathHelper.Comparison);
		}
	}
}
