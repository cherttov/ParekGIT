using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record GitStash
	{
		public GitStash() { }

		[SetsRequiredMembers]
		public GitStash(string selector, string commitHash, string message, string? branchName = null)
		{
			Selector = selector;
			CommitHash = commitHash;
			Message = message;
			BranchName = branchName ?? string.Empty;
		}

		public required string Selector { get; init; }
		public required string CommitHash { get; init; }
		public required string Message { get; init; }
		public string BranchName { get; init; } = string.Empty;
	}
}
