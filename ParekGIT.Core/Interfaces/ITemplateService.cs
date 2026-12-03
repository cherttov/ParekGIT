using ParekGIT.Core.Models;

namespace ParekGIT.Core.Interfaces
{
	public interface ITemplateService
	{
		BranchFilesInfo GetBranchFilesInfo(string repoPath);
		Task WriteGitIgnoreAsync(string repoPath, string templateName);
		Task WriteLicenseAsync(string repoPath, string templateName, string year, string organization, string project);
	}
}
