using ParekGIT.Core.Models;

namespace ParekGIT.Core.Interfaces
{
	public interface ITemplateService
	{
		BranchFilesInfo GetBranchFilesInfo(string repoPath);
		Task WriteLicenseAsync(string repoPath, string templateName, string year, string organization, string project);
		Task WriteGitIgnoreAsync(string repoPath, string templateName);
		Task WriteGitAttributesAsync(string repoPath, string templateName, string eol, string customRules);
	}
}
