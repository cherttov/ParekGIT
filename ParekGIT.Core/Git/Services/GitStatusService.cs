using ParekGIT.Core.Git.Parsers;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Core.Models;

namespace ParekGIT.Core.Git.Services
{
	internal sealed class GitStatusService : IGitStatusService
	{
		private readonly IGitCommandExecutor _executor;
		private readonly IFileSystemService _fileSystem;

		// Constructor
		public GitStatusService(IGitCommandExecutor executor, IFileSystemService fileSystem)
		{
			_executor = executor;
			_fileSystem = fileSystem;
		}

		// Public methods
		public async Task<IEnumerable<GitFileStatus>> GetStatusAsync(string repoPath) =>
			GitStatusParser.Parse(await _executor.ExecuteAsync(repoPath, ["status", "--porcelain", "-z", "-uall"]));

		public async Task<string> GetFileDiffAsync(string repoPath, string filePath)
		{
			bool hasHead = await HasHeadCommitAsync(repoPath);
			string[] diffArgs = hasHead
				? ["diff", "HEAD", "--", filePath]
				: ["diff", "--cached", "--", filePath];

			string rawOutput = await _executor.ExecuteAsync(repoPath, diffArgs);

			// If empty, must be untracked file (read directly)
			if (string.IsNullOrWhiteSpace(rawOutput))
			{
				string fullPath = Path.Combine(repoPath, filePath);
				if (_fileSystem.FileExists(fullPath))
				{
					// Binary check
					byte[] header = await _fileSystem.ReadBytesAsync(fullPath, 8000);
					if (Array.IndexOf(header, (byte)0) >= 0)
						return string.Empty;

					string rawText = await _fileSystem.ReadAllTextAsync(fullPath);
					if (rawText.Length == 0)
						return string.Empty;

					if (rawText.EndsWith("\r\n", StringComparison.Ordinal))
						rawText = rawText[..^2];
					else if (rawText.EndsWith('\n') || rawText.EndsWith('\r'))
						rawText = rawText[..^1];

					var lines = rawText.Split(["\r\n", "\r", "\n"], StringSplitOptions.None);
					return string.Join("\n", lines.Select(line => "+" + line));
				}
			}

			return rawOutput;
		}

		public async Task<string> GetHistoryFileDiffAsync(string repoPath, string commitHash, string filePath) =>
			await _executor.ExecuteAsync(repoPath, ["show", "--diff-merges=first-parent", "--format=", commitHash, "--", filePath]);

		public async Task<int> GetCommitsAheadAsync(string repoPath) =>
			await GetRevListCountAsync(repoPath, "@{u}..HEAD");

		public async Task<int> GetCommitsBehindAsync(string repoPath) =>
			await GetRevListCountAsync(repoPath, "HEAD..@{u}");

		public async Task<string?> GetRemoteUrlAsync(string repoPath)
		{
			string rawOutput = await _executor.ExecuteAsync(repoPath, ["config", "--get", "remote.origin.url"], 1);
			return string.IsNullOrWhiteSpace(rawOutput) ? null : rawOutput;
		}

		// Private helpers
		private async Task<int> GetRevListCountAsync(string repoPath, string range)
		{
			string rawOutput = await _executor.ExecuteAsync(repoPath, ["rev-list", "--count", range], 128);
			return int.TryParse(rawOutput, out int count) ? count : 0;
		}

		private async Task<bool> HasHeadCommitAsync(string repoPath)
		{
			string output = await _executor.ExecuteAsync(repoPath, ["rev-parse", "--verify", "--quiet", "HEAD"], 1);
			return !string.IsNullOrWhiteSpace(output);
		}
	}
}
