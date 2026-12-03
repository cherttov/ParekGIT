using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record CreateRepoRequest
	{
		public CreateRepoRequest() { }

		[SetsRequiredMembers]
		public CreateRepoRequest(string repoName, string localPath, string? gitIgnore, string? license,
			string? licenseYear, string? licenseOrganization, string? licenseProject)
		{
			RepoName = repoName;
			LocalPath = localPath;
			GitIgnore = gitIgnore ?? "None";
			License = license ?? "None";
			LicenseYear = licenseYear ?? null;
			LicenseOrganization = licenseOrganization ?? null;
			LicenseProject = licenseProject ?? null;
		}

		public required string RepoName { get; init; }
		public required string LocalPath { get; init; }
		public string GitIgnore { get; init; } = "None";
		public string License { get; init; } = "None";
		public string? LicenseYear { get; init; } = null;
		public string? LicenseOrganization { get; init; } = null;
		public string? LicenseProject { get; init; } = null;
	}
}
