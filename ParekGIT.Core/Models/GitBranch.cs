using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record GitBranch
	{
		public GitBranch() { }

		[SetsRequiredMembers]
		public GitBranch(string name, string targetCommitHash, bool isCurrent = false, bool isRemote = false,
			bool isDetached = false, string? remoteBranch = null)
		{
			Name = name;
			IsCurrent = isCurrent;
			IsRemote = isRemote;
			IsDetached = isDetached;
			TargetCommitHash = targetCommitHash;
			RemoteBranch = remoteBranch ?? string.Empty;
		}

		public required string Name { get; init; }
		public bool IsCurrent { get; init; } = false;
		public bool IsRemote { get; init; } = false;
		public bool IsDetached { get; init; } = false;
		public required string TargetCommitHash { get; init; }
		public string RemoteBranch { get; init; } = string.Empty;
	}
}
