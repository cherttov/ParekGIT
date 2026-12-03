using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record GitCommit
	{
		public GitCommit() { }

		[SetsRequiredMembers]
		public GitCommit(string hash, string message, string author, string timeAgo, DateTime commitDate)
		{
			Hash = hash;
			Message = message;
			Author = author;
			TimeAgo = timeAgo;
			CommitDate = commitDate;
		}

		public required string Hash { get; init; }
		public required string Message { get; init; }
		public required string Author { get; init; }
		public required string TimeAgo { get; init; }
		public required DateTime CommitDate { get; init; }
	}
}
