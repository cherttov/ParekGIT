namespace ParekGIT.Core.Interfaces.Git
{
	internal interface IGitCommandExecutor
	{
		Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, params int[] successExitCodes);
		Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, CancellationToken cancellationToken, params int[] successExitCodes);
	}
}
