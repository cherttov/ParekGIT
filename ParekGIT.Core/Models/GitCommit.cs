using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record GitCommit
	{
		public GitCommit() { }

		[SetsRequiredMembers]
		public GitCommit(string hash, string message, GitAuthor author, string timeAgo, DateTime commitDate, string? description = null)
		{
			Hash = hash;
			Message = message;
			Description = description ?? string.Empty;
			Author = author;
			TimeAgo = timeAgo;
			CommitDate = commitDate;
		}

		public required string Hash { get; init; }
		public required string Message { get; init; }
		public string Description { get; init; } = string.Empty;
		public required GitAuthor Author { get; init; }
		public required string TimeAgo { get; init; }
		public required DateTime CommitDate { get; init; }
	}
}
