using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces;
using Photino.NET;

namespace ParekGIT.Bridge.Services
{
	internal sealed class RepoWatcherNotifier : IRepoWatcherNotifier
	{
		private readonly PhotinoWindow _window;
		private readonly IRepositoryWatcher _repoWatcher;

		// Constructor
		public RepoWatcherNotifier(PhotinoWindow window, IRepositoryWatcher repoWatcher)
		{
			_window = window;
			_repoWatcher = repoWatcher;
			_repoWatcher.OnFilesChanged += HandleFilesChanged;
		}

		public void Dispose() =>
			_repoWatcher.OnFilesChanged -= HandleFilesChanged;

		// Private methods
		private void HandleFilesChanged(object? sender, string repoPath) =>
			_window.SendIpc("REPO_FILES_CHANGED", new { repoPath });
	}
}
