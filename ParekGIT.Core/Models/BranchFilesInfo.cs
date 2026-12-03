namespace ParekGIT.Core.Models
{
	public record BranchFilesInfo
	{
		public required bool HasLicense { get; init; }
		public required bool HasGitIgnore{ get; init; }
		public required bool HasGitAttributes { get; init; }
	}
}
