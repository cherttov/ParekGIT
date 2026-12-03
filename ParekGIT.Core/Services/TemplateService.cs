using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Models;

namespace ParekGIT.Core.Services
{
	internal sealed class TemplateService : ITemplateService
	{
		private readonly IFileSystemService _fileSystem;
		private readonly ILogger _logger;

		private readonly string _gitIgnoreTemplatesDir;
		private readonly string _licenseTemplatesDir;

		// Constructor
		public TemplateService(IFileSystemService fileSystem, ILogger logger)
		{
			_fileSystem = fileSystem;
			_logger = logger;

			string baseDir = AppContext.BaseDirectory;
			_gitIgnoreTemplatesDir = Path.Combine(baseDir, "wwwroot", "templates", "gitignore");
			_licenseTemplatesDir = Path.Combine(baseDir, "wwwroot", "templates", "license");
		}

		// Public methods
		public BranchFilesInfo GetBranchFilesInfo(string repoPath)
		{
			if (string.IsNullOrWhiteSpace(repoPath) || !_fileSystem.DirectoryExists(repoPath))
				return new BranchFilesInfo { HasLicense = false, HasGitIgnore = false, HasGitAttributes = false };

			return new BranchFilesInfo
			{
				HasLicense = _fileSystem.FileExists(Path.Combine(repoPath, "LICENSE")),
				HasGitIgnore = _fileSystem.FileExists(Path.Combine(repoPath, ".gitignore")),
				HasGitAttributes = _fileSystem.FileExists(Path.Combine(repoPath, ".gitattributes"))
			};
		}

		public async Task WriteGitIgnoreAsync(string repoPath, string templateName)
		{
			string destinationPath = Path.Combine(repoPath, ".gitignore");
			if (_fileSystem.FileExists(destinationPath))
				throw new InvalidOperationException("A '.gitignore' file already exists on this branch.");

			string templatePath = ResolveTemplatePath(_gitIgnoreTemplatesDir, templateName, "GitIgnore");
			string content = await _fileSystem.ReadAllTextAsync(templatePath);

			await _fileSystem.WriteAllTextAsync(destinationPath, content);
		}

		public async Task WriteLicenseAsync(string repoPath, string templateName, string year, string organization, string project)
		{
			string destinationPath = Path.Combine(repoPath, "LICENSE");
			if (_fileSystem.FileExists(destinationPath))
				throw new InvalidOperationException("A 'LICENSE' file already exists on this branch.");

			string templatePath = ResolveTemplatePath(_licenseTemplatesDir, templateName, "LICENSE");
			string content = await _fileSystem.ReadAllTextAsync(templatePath);

			// Replace placeholders
			content = content
					.Replace("{{ year }}", string.IsNullOrWhiteSpace(year) ? DateTime.Now.Year.ToString() : year)
					.Replace("{{ organization }}", string.IsNullOrWhiteSpace(organization) ? "Unknown Author" : organization)
					.Replace("{{ project }}", string.IsNullOrWhiteSpace(project) ? "Unknown Project" : project);

			// Warn about unresolved placeholders
			if (content.Contains("{{") && content.Contains("}}"))
				await _logger.LogWarningAsync($"Template '{templateName}' may contain unhandled placeholders after substitution.");

			await _fileSystem.WriteAllTextAsync(destinationPath, content);
		}

		// Private helpers
		private string ResolveTemplatePath(string templatesDir, string templateName, string label)
		{
			if (string.IsNullOrWhiteSpace(templateName) || Path.GetFileName(templateName) != templateName)
				throw new ArgumentException($"Invalid {label} template name '{templateName}'.", nameof(templateName));

			string templatePath = Path.Combine(templatesDir, $"{templateName}.txt");
			if (!_fileSystem.FileExists(templatePath))
				throw new FileNotFoundException($"{label} template '{templateName}' not found.");

			return templatePath;
		}
	}
}
