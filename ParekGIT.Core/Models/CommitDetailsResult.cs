using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record CommitDetailsResult
	{
		public CommitDetailsResult() { }

		[SetsRequiredMembers]
		public CommitDetailsResult(GitAuthor author, string message, List<GitFileStatus>? files = null)
		{
			Author = author;
			Message = message;
			Files = files ?? [];
		}

		public required GitAuthor Author { get; init; }
		public required string Message { get; init; }
		public List<GitFileStatus> Files { get; init; } = [];
	}
}
