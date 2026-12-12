using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Services;

namespace ParekGIT.Core.Tests.Services
{
	public class TemplateServiceTests
	{
		private const string RepoPath = @"C:\Repos\Sample";

		// Public tests
		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("   ")]
		public void GetBranchFilesInfo_NullOrWhitespaceRepoPath_ReturnsAllFalse(string? repoPath)
		{
			// Arrange
			var fileSystem = new FakeFileSystemService { DirectoryExistsResult = true };
			var service = new TemplateService(fileSystem, new FakeLogger());

			// Act
			var info = service.GetBranchFilesInfo(repoPath!);

			// Assert
			Assert.False(info.HasLicense);
			Assert.False(info.HasGitIgnore);
			Assert.False(info.HasGitAttributes);
			Assert.Empty(fileSystem.CheckedFiles);
		}

		[Fact]
		public void GetBranchFilesInfo_MissingRepositoryDirectory_ReturnsAllFalse()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService { DirectoryExistsResult = false };
			var service = new TemplateService(fileSystem, new FakeLogger());

			// Act
			var info = service.GetBranchFilesInfo(RepoPath);

			// Assert
			Assert.False(info.HasLicense);
			Assert.False(info.HasGitIgnore);
			Assert.False(info.HasGitAttributes);
			Assert.Empty(fileSystem.CheckedFiles);
		}

		[Fact]
		public void GetBranchFilesInfo_ExistingDirectoryWithSubsetOfFiles_DetectsPresentFiles()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService { DirectoryExistsResult = true };
			fileSystem.AddFile(Path.Combine(RepoPath, "LICENSE"), "MIT");
			fileSystem.AddFile(Path.Combine(RepoPath, ".gitattributes"), "* text=auto");
			var service = new TemplateService(fileSystem, new FakeLogger());

			// Act
			var info = service.GetBranchFilesInfo(RepoPath);

			// Assert
			Assert.True(info.HasLicense);
			Assert.False(info.HasGitIgnore);
			Assert.True(info.HasGitAttributes);
		}

		[Fact]
		public async Task WriteLicenseAsync_LicenseAlreadyExists_ThrowsInvalidOperationException()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			fileSystem.AddFile(Path.Combine(RepoPath, "LICENSE"), "existing");
			var service = new TemplateService(fileSystem, new FakeLogger());

			// Act
			Func<Task> act = () => service.WriteLicenseAsync(RepoPath, "MIT", "2026", "ParekOrg", "ParekGIT");

			// Assert
			var ex = await Assert.ThrowsAsync<InvalidOperationException>(act);
			Assert.Equal("A 'LICENSE' file already exists on this branch.", ex.Message);
			Assert.Empty(fileSystem.WrittenFiles);
		}

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("   ")]
		[InlineData("../MIT")]
		[InlineData("nested/MIT")]
		public async Task WriteLicenseAsync_InvalidTemplateName_ThrowsArgumentException(string? templateName)
		{
			// Arrange
			var service = new TemplateService(new FakeFileSystemService(), new FakeLogger());

			// Act
			Func<Task> act = () => service.WriteLicenseAsync(RepoPath, templateName!, "2026", "ParekOrg", "ParekGIT");

			// Assert
			await Assert.ThrowsAsync<ArgumentException>(act);
		}

		[Fact]
		public async Task WriteLicenseAsync_MissingTemplateFile_ThrowsFileNotFoundException()
		{
			// Arrange
			var service = new TemplateService(new FakeFileSystemService(), new FakeLogger());

			// Act
			Func<Task> act = () => service.WriteLicenseAsync(RepoPath, "NonExistentLicense", "2026", "ParekOrg", "ParekGIT");

			// Assert
			var ex = await Assert.ThrowsAsync<FileNotFoundException>(act);
			Assert.Contains("NonExistentLicense", ex.Message);
		}

		[Fact]
		public async Task WriteLicenseAsync_ExplicitMetadata_SubstitutesPlaceholdersAndWritesFileWithoutWarning()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			fileSystem.AddFile(
				GetTemplateFilePath("license", "MIT"),
				"Copyright (c) {{ year }} {{ organization }} - {{ project }}"
			);
			var logger = new FakeLogger();
			var service = new TemplateService(fileSystem, logger);

			// Act
			await service.WriteLicenseAsync(RepoPath, "MIT", "2026", "ParekOrg", "ParekGIT");

			// Assert
			string destination = Path.Combine(RepoPath, "LICENSE");
			Assert.Equal("Copyright (c) 2026 ParekOrg - ParekGIT", fileSystem.WrittenFiles[destination]);
			Assert.Empty(logger.Warnings);
		}

		[Fact]
		public async Task WriteLicenseAsync_BlankMetadata_UsesDefaultFallbacks()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			fileSystem.AddFile(
				GetTemplateFilePath("license", "MIT"),
				"{{ year }} | {{ organization }} | {{ project }}"
			);
			var service = new TemplateService(fileSystem, new FakeLogger());
			string expectedYear = DateTime.Now.Year.ToString();

			// Act
			await service.WriteLicenseAsync(RepoPath, "MIT", "   ", "", null!);

			// Assert
			string destination = Path.Combine(RepoPath, "LICENSE");
			Assert.Equal($"{expectedYear} | Unknown Author | Unknown Project", fileSystem.WrittenFiles[destination]);
		}

		[Fact]
		public async Task WriteLicenseAsync_UnhandledPlaceholdersRemain_LogsWarningAndStillWritesFile()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			fileSystem.AddFile(
				GetTemplateFilePath("license", "CustomLicense"),
				"Copyright {{ year }} {{ unknown_token }}"
			);
			var logger = new FakeLogger();
			var service = new TemplateService(fileSystem, logger);

			// Act
			await service.WriteLicenseAsync(RepoPath, "CustomLicense", "2026", "Org", "Proj");

			// Assert
			string warning = Assert.Single(logger.Warnings);
			Assert.Contains("CustomLicense", warning);
			Assert.Equal("Copyright 2026 {{ unknown_token }}", fileSystem.WrittenFiles[Path.Combine(RepoPath, "LICENSE")]);
		}

		[Fact]
		public async Task WriteGitIgnoreAsync_GitIgnoreAlreadyExists_ThrowsInvalidOperationException()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			fileSystem.AddFile(Path.Combine(RepoPath, ".gitignore"), "bin/");
			var service = new TemplateService(fileSystem, new FakeLogger());

			// Act
			Func<Task> act = () => service.WriteGitIgnoreAsync(RepoPath, "VisualStudio");

			// Assert
			var ex = await Assert.ThrowsAsync<InvalidOperationException>(act);
			Assert.Equal("A '.gitignore' file already exists on this branch.", ex.Message);
			Assert.Empty(fileSystem.WrittenFiles);
		}

		[Theory]
		[InlineData("")]
		[InlineData("   ")]
		[InlineData("../VisualStudio")]
		public async Task WriteGitIgnoreAsync_InvalidTemplateName_ThrowsArgumentException(string templateName)
		{
			// Arrange
			var service = new TemplateService(new FakeFileSystemService(), new FakeLogger());

			// Act
			Func<Task> act = () => service.WriteGitIgnoreAsync(RepoPath, templateName);

			// Assert
			await Assert.ThrowsAsync<ArgumentException>(act);
		}

		[Fact]
		public async Task WriteGitIgnoreAsync_MissingTemplateFile_ThrowsFileNotFoundException()
		{
			// Arrange
			var service = new TemplateService(new FakeFileSystemService(), new FakeLogger());

			// Act
			Func<Task> act = () => service.WriteGitIgnoreAsync(RepoPath, "UnknownIgnore");

			// Assert
			await Assert.ThrowsAsync<FileNotFoundException>(act);
		}

		[Fact]
		public async Task WriteGitIgnoreAsync_ValidTemplate_CopiesTemplateContentToRepository()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			const string expectedContent = "bin/\nobj/\n.vs/\n";
			fileSystem.AddFile(GetTemplateFilePath("gitignore", "VisualStudio"), expectedContent);
			var service = new TemplateService(fileSystem, new FakeLogger());

			// Act
			await service.WriteGitIgnoreAsync(RepoPath, "VisualStudio");

			// Assert
			Assert.Equal(expectedContent, fileSystem.WrittenFiles[Path.Combine(RepoPath, ".gitignore")]);
		}

		[Fact]
		public async Task WriteGitAttributesAsync_GitAttributesAlreadyExists_ThrowsInvalidOperationException()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			fileSystem.AddFile(Path.Combine(RepoPath, ".gitattributes"), "* text=auto");
			var service = new TemplateService(fileSystem, new FakeLogger());

			// Act
			Func<Task> act = () => service.WriteGitAttributesAsync(RepoPath, "Default", "lf", string.Empty);

			// Assert
			var ex = await Assert.ThrowsAsync<InvalidOperationException>(act);
			Assert.Equal("A '.gitattributes' file already exists on this branch.", ex.Message);
			Assert.Empty(fileSystem.WrittenFiles);
		}

		[Theory]
		[InlineData("custom", "")]
		[InlineData("CUSTOM", "   ")]
		[InlineData("Custom", null)]
		public async Task WriteGitAttributesAsync_CustomTemplateWithBlankRules_ThrowsArgumentException(string templateName, string? customRules)
		{
			// Arrange
			var service = new TemplateService(new FakeFileSystemService(), new FakeLogger());

			// Act
			Func<Task> act = () => service.WriteGitAttributesAsync(RepoPath, templateName, "lf", customRules!);

			// Assert
			await Assert.ThrowsAsync<ArgumentException>(act);
		}

		[Fact]
		public async Task WriteGitAttributesAsync_CustomTemplateWithRules_WritesTrimmedRulesWithTrailingNewline()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			var service = new TemplateService(fileSystem, new FakeLogger());

			// Act
			await service.WriteGitAttributesAsync(RepoPath, "Custom", "lf", "  *.png binary  ");

			// Assert
			Assert.Equal("*.png binary" + Environment.NewLine, fileSystem.WrittenFiles[Path.Combine(RepoPath, ".gitattributes")]);
		}

		[Theory]
		[InlineData(null, "* text=auto eol=lf")]
		[InlineData("", "* text=auto eol=lf")]
		[InlineData("lf", "* text=auto eol=lf")]
		[InlineData("LF", "* text=auto eol=lf")]
		[InlineData("crlf", "* text=auto eol=crlf")]
		[InlineData("CRLF", "* text=auto eol=crlf")]
		[InlineData("auto", "* text=auto")]
		[InlineData("AUTO", "* text=auto")]
		public async Task WriteGitAttributesAsync_ValidEolOptions_SubstitutesExpectedEolAttribute(string? eol, string expectedContent)
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			fileSystem.AddFile(GetTemplateFilePath("gitattributes", "Standard"), "* text=auto{{ eol_attr }}");
			var service = new TemplateService(fileSystem, new FakeLogger());

			// Act
			await service.WriteGitAttributesAsync(RepoPath, "Standard", eol!, string.Empty);

			// Assert
			Assert.Equal(expectedContent, fileSystem.WrittenFiles[Path.Combine(RepoPath, ".gitattributes")]);
		}

		[Fact]
		public async Task WriteGitAttributesAsync_InvalidEolOption_ThrowsArgumentException()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			fileSystem.AddFile(GetTemplateFilePath("gitattributes", "Standard"), "* text=auto{{ eol_attr }}");
			var service = new TemplateService(fileSystem, new FakeLogger());

			// Act
			Func<Task> act = () => service.WriteGitAttributesAsync(RepoPath, "Standard", "cr", string.Empty);

			// Assert
			var ex = await Assert.ThrowsAsync<ArgumentException>(act);
			Assert.Contains("cr", ex.Message);
		}

		[Fact]
		public async Task WriteGitAttributesAsync_StandardTemplateWithCustomRulesAndUnhandledPlaceholder_LogsWarningAndAppendsCustomRules()
		{
			// Arrange
			var fileSystem = new FakeFileSystemService();
			fileSystem.AddFile(
				GetTemplateFilePath("gitattributes", "Extended"),
				"* text=auto{{ eol_attr }}\n# {{ extra_placeholder }}   \n"
			);
			var logger = new FakeLogger();
			var service = new TemplateService(fileSystem, logger);

			// Act
			await service.WriteGitAttributesAsync(RepoPath, "Extended", "lf", "  *.zip binary  ");

			// Assert
			string warning = Assert.Single(logger.Warnings);
			Assert.Contains("Extended", warning);
			string expected = "* text=auto eol=lf\n# {{ extra_placeholder }}"
				+ Environment.NewLine
				+ Environment.NewLine
				+ "*.zip binary"
				+ Environment.NewLine;
			Assert.Equal(expected, fileSystem.WrittenFiles[Path.Combine(RepoPath, ".gitattributes")]);
		}

		// Private helpers
		private static string GetTemplateFilePath(string category, string templateName) =>
			Path.Combine(AppContext.BaseDirectory, "wwwroot", "templates", category, $"{templateName}.txt");

		private sealed class FakeLogger : ILogger
		{
			public List<string> Warnings { get; } = [];

			public Task LogWarningAsync(string message)
			{
				Warnings.Add(message);
				return Task.CompletedTask;
			}

			public Task LogErrorAsync(string message, Exception? exception = null) => Task.CompletedTask;
			public Task LogInfoAsync(string message) => Task.CompletedTask;
		}

		private sealed class FakeFileSystemService : IFileSystemService
		{
			private readonly Dictionary<string, string> _files = new(StringComparer.OrdinalIgnoreCase);

			public bool DirectoryExistsResult { get; init; }
			public List<string> CheckedFiles { get; } = [];
			public Dictionary<string, string> WrittenFiles { get; } = new(StringComparer.OrdinalIgnoreCase);

			public void AddFile(string path, string content) => _files[path] = content;

			public bool DirectoryExists(string path) => DirectoryExistsResult;

			public bool FileExists(string path)
			{
				CheckedFiles.Add(path);
				return _files.ContainsKey(path);
			}

			public Task<string> ReadAllTextAsync(string path) => Task.FromResult(_files[path]);

			public Task WriteAllTextAsync(string path, string content)
			{
				WrittenFiles[path] = content;
				return Task.CompletedTask;
			}

			public Task CreateDirectoryAsync(string path) => throw new NotSupportedException();
			public Task<string[]> ReadAllLinesAsync(string path) => throw new NotSupportedException();
			public Task<byte[]> ReadBytesAsync(string path, int maxCount) => throw new NotSupportedException();
			public Task WriteAllTextAtomicAsync(string path, string content) => throw new NotSupportedException();
			public Task AppendAllTextAsync(string path, string content) => throw new NotSupportedException();
			public Task<IEnumerable<string>> GetFileSystemEntriesAsync(string path, string searchPattern, SearchOption searchOption) => throw new NotSupportedException();
			public Task<IEnumerable<string>> EnumerateFilesAsync(string dir, string pattern) => throw new NotSupportedException();
			public Task<long> GetFileSizeAsync(string path) => throw new NotSupportedException();
			public Task<DateTime> GetDirectoryLastAccessTimeUtcAsync(string path) => throw new NotSupportedException();
			public Task MoveDirectoryToRecycleBinAsync(string path) => throw new NotSupportedException();
			public Task DeleteFileAsync(string path) => throw new NotSupportedException();
		}
	}
}
