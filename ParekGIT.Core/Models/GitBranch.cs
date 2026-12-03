using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record GitBranch
	{
		public GitBranch() { }

		[SetsRequiredMembers]
		public GitBranch(string name, bool? isCurrent, bool? isRemote, bool? isDetached, string targetCommitHash, string? remoteBranch)
		{
			Name = name;
			IsCurrent = isCurrent ?? false;
			IsRemote = isRemote ?? false;
			IsDetached = isDetached ?? false;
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
