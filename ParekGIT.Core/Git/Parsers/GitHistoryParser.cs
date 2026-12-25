using ParekGIT.Core.Git.Helpers;
using ParekGIT.Core.Models;

namespace ParekGIT.Core.Git.Parsers
{
	internal static class GitHistoryParser
	{
		internal static IEnumerable<GitCommit> Parse(string rawOutput)
		{
			var commits = new List<GitCommit>();
			if (string.IsNullOrWhiteSpace(rawOutput)) return commits;

			var records = rawOutput.Split('\x1e', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			foreach (var record in records)
			{
				var parts = record.Split('\x1f');
				if (parts.Length != 7) continue;

				if (!long.TryParse(parts[6], out long unixTimestamp)) continue;

				commits.Add(new GitCommit
				{
					Hash = parts[0].Trim(),
					Message = parts[1].Trim(),
					Description = parts[2].Trim(),
					Author = new GitAuthor(parts[3].Trim(), parts[4].Trim()),
					TimeAgo = parts[5].Trim(),
					CommitDate = DateTimeOffset.FromUnixTimeSeconds(unixTimestamp).LocalDateTime
				});
			}

			return commits;
		}
	}
}
