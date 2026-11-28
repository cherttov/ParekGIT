namespace ParekGIT.Core.Interfaces
{
	public interface IRepositoryWatcher : IDisposable
	{
		event EventHandler<string>? OnFilesChanged;
		void WatchRepository(string repoPath);
		void StopWatching();
	}
}
