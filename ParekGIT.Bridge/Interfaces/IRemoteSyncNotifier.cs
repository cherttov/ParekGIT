namespace ParekGIT.Bridge.Interfaces
{
	public interface IRemoteSyncNotifier
	{
		void NotifyCommitsBehind(string repoPath, int commitsBehind, int commitsAhead);
		Task NotifySyncStatusAsync(string repoPath);
		Task RefreshRemoteSyncStatusAsync(string repoPath);
	}
}
