using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record CommitDetailsResult
	{
		public CommitDetailsResult() { }

		[SetsRequiredMembers]
		public CommitDetailsResult(string author, string message, List<GitFileStatus>? files)
		{
			Author = author;
			Message = message;
			Files = files ?? [];
		}

		public required string Author { get; init; }
		public required string Message { get; init; }
		public List<GitFileStatus> Files { get; init; } = [];
	}
}
