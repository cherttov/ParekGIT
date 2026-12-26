using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record BranchFilesInfo
	{
		public BranchFilesInfo() { }

		[SetsRequiredMembers]
		public BranchFilesInfo(bool hasLicense, bool hasGitIgnore, bool hasGitAttributes)
		{
			HasLicense = hasLicense;
			HasGitIgnore = hasGitIgnore;
			HasGitAttributes = hasGitAttributes;
		}

		public required bool HasLicense { get; init; }
		public required bool HasGitIgnore { get; init; }
		public required bool HasGitAttributes { get; init; }
	}
}
