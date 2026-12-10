using ParekGIT.Core.Git.Services;
using ParekGIT.Core.Helpers;
using ParekGIT.Core.Interfaces;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Core.Models;

namespace ParekGIT.Core.Tests.Git.Services
{
	public class GitRepositoryServiceTests
	{
		// Public tests
		[Fact]
		public async Task CreateRepositoryAsync_DirectoryAlreadyExists_ThrowsAndDoesNotInitialize()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var templates = new FakeTemplateService();
			var fileSystem = new FakeFileSystemService(directoryExists: true);
			var config = new FakeGitConfigService();
			var service = new GitRepositoryService(executor, templates, fileSystem, config);
			var request = new CreateRepoRequest
			{
				RepoName = "ExistingRepo",
				LocalPath = @"C:\Repos"
			};

			// Act
			Func<Task> act = () => service.CreateRepositoryAsync(request);

			// Assert
			var ex = await Assert.ThrowsAsync<Exception>(act);
			Assert.Equal("Directory 'ExistingRepo' already exists.", ex.Message);
			Assert.Null(fileSystem.CreatedDirectory);
			Assert.Empty(executor.Calls);
		}

		[Fact]
		public async Task CreateRepositoryAsync_NoneGitIgnoreAndNoneLicense_InitsStagesAndCommitsWithoutTemplates()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var templates = new FakeTemplateService();
			var fileSystem = new FakeFileSystemService(directoryExists: false);
			var config = new FakeGitConfigService();
			var service = new GitRepositoryService(executor, templates, fileSystem, config);
			var request = new CreateRepoRequest(
				repoName: "MyRepo",
				localPath: @"C:\Repos\",
				gitIgnore: "none",
				license: "None",
				licenseYear: null,
				licenseOrganization: null,
				licenseProject: null
			);

			string expectedPath = PathHelper.Normalize(Path.Combine(@"C:\Repos\", "MyRepo"));

			// Act
			var repo = await service.CreateRepositoryAsync(request);

			// Assert
			Assert.Equal(expectedPath, fileSystem.CreatedDirectory);
			Assert.Null(templates.GitIgnoreCall);
			Assert.Null(templates.LicenseCall);
			Assert.False(config.GetGlobalConfigCalled);
			Assert.Equal(3, executor.Calls.Count);
			Assert.Equal(expectedPath, executor.Calls[0].RepoPath);
			Assert.Equal<string>(["init", "-b", "main"], executor.Calls[0].Args);
			Assert.Equal<string>(["add", "."], executor.Calls[1].Args);
			Assert.Equal<string>(["commit", "--allow-empty", "-m", "Initial commit"], executor.Calls[2].Args);
			Assert.NotEqual(Guid.Empty, repo.Id);
			Assert.Equal("MyRepo", repo.Name);
			Assert.Equal(expectedPath, repo.AbsolutePath);
		}

		[Fact]
		public async Task CreateRepositoryAsync_WithExplicitTemplates_WritesGitIgnoreAndLicenseWithProvidedMetadata()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var templates = new FakeTemplateService();
			var fileSystem = new FakeFileSystemService(directoryExists: false);
			var config = new FakeGitConfigService(new GitConfigInfo("Global User", "global@example.com"));
			var service = new GitRepositoryService(executor, templates, fileSystem, config);
			var request = new CreateRepoRequest(
				repoName: "MyRepo",
				localPath: @"C:\Repos",
				gitIgnore: "VisualStudio",
				license: "MIT",
				licenseYear: "2026",
				licenseOrganization: "ParekOrg",
				licenseProject: "ParekGIT"
			);
			string expectedPath = PathHelper.Normalize(Path.Combine(@"C:\Repos", "MyRepo"));

			// Act
			await service.CreateRepositoryAsync(request);

			// Assert
			Assert.NotNull(templates.GitIgnoreCall);
			Assert.Equal((expectedPath, "VisualStudio"), templates.GitIgnoreCall.Value);
			Assert.True(config.GetGlobalConfigCalled);
			Assert.NotNull(templates.LicenseCall);
			Assert.Equal((expectedPath, "MIT", "2026", "ParekOrg", "ParekGIT"), templates.LicenseCall.Value);
		}

		[Fact]
		public async Task CreateRepositoryAsync_WithLicenseAndBlankMetadata_FallsBackToCurrentYearGlobalNameAndRepoName()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var templates = new FakeTemplateService();
			var fileSystem = new FakeFileSystemService(directoryExists: false);
			var config = new FakeGitConfigService(new GitConfigInfo("Fallback Author", "author@example.com"));
			var service = new GitRepositoryService(executor, templates, fileSystem, config);
			var request = new CreateRepoRequest(
				repoName: "FallbackRepo",
				localPath: @"C:\Repos",
				gitIgnore: "None",
				license: "Apache-2.0",
				licenseYear: "   ",
				licenseOrganization: "",
				licenseProject: null
			);
			string expectedPath = PathHelper.Normalize(Path.Combine(@"C:\Repos", "FallbackRepo"));
			string expectedYear = DateTime.Now.Year.ToString();

			// Act
			await service.CreateRepositoryAsync(request);

			// Assert
			Assert.NotNull(templates.LicenseCall);
			Assert.Equal(expectedPath, templates.LicenseCall.Value.RepoPath);
			Assert.Equal("Apache-2.0", templates.LicenseCall.Value.TemplateName);
			Assert.Equal(expectedYear, templates.LicenseCall.Value.Year);
			Assert.Equal("Fallback Author", templates.LicenseCall.Value.Organization);
			Assert.Equal("FallbackRepo", templates.LicenseCall.Value.Project);
		}

		[Fact]
		public async Task CloneRepositoryAsync_AsLocalFalse_ClonesWithoutRemovingOrigin()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitRepositoryService(
				executor,
				new FakeTemplateService(),
				new FakeFileSystemService(false),
				new FakeGitConfigService()
			);
			using var cts = new CancellationTokenSource();

			// Act
			await service.CloneRepositoryAsync("https://github.com/user/repo.git", asLocal: false, @"C:\Repos\Cloned", cts.Token);

			// Assert
			var call = Assert.Single(executor.Calls);
			Assert.Null(call.RepoPath);
			Assert.Equal<string>(["clone", "--", "https://github.com/user/repo.git", @"C:\Repos\Cloned"], call.Args);
			Assert.Equal(cts.Token, call.CancellationToken);
		}

		[Fact]
		public async Task CloneRepositoryAsync_AsLocalTrue_ClonesAndRemovesOriginRemote()
		{
			// Arrange
			var executor = new FakeGitCommandExecutor();
			var service = new GitRepositoryService(
				executor,
				new FakeTemplateService(),
				new FakeFileSystemService(false),
				new FakeGitConfigService()
			);
			using var cts = new CancellationTokenSource();

			// Act
			await service.CloneRepositoryAsync("https://github.com/user/repo.git", asLocal: true, @"C:\Repos\Cloned", cts.Token);

			// Assert
			Assert.Equal(2, executor.Calls.Count);
			Assert.Null(executor.Calls[0].RepoPath);
			Assert.Equal<string>(["clone", "--", "https://github.com/user/repo.git", @"C:\Repos\Cloned"], executor.Calls[0].Args);
			Assert.Equal(cts.Token, executor.Calls[0].CancellationToken);
			Assert.Equal(@"C:\Repos\Cloned", executor.Calls[1].RepoPath);
			Assert.Equal<string>(["remote", "remove", "origin"], executor.Calls[1].Args);
		}

		// Private helpers
		private sealed record ExecutedCommand(
			string? RepoPath,
			IReadOnlyList<string> Args,
			CancellationToken CancellationToken
		);

		private sealed class FakeGitCommandExecutor : IGitCommandExecutor
		{
			public List<ExecutedCommand> Calls { get; } = [];

			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, params int[] successExitCodes) =>
				ExecuteAsync(repoPath, args, CancellationToken.None, successExitCodes);
			public Task<string> ExecuteAsync(string? repoPath, IEnumerable<string> args, CancellationToken cancellationToken, params int[] successExitCodes)
			{
				Calls.Add(new ExecutedCommand(repoPath, [.. args], cancellationToken));
				return Task.FromResult(string.Empty);
			}
		}

		private sealed class FakeTemplateService : ITemplateService
		{
			public (string RepoPath, string TemplateName)? GitIgnoreCall { get; private set; }
			public (string RepoPath, string TemplateName, string Year, string Organization, string Project)? LicenseCall { get; private set; }

			public BranchFilesInfo GetBranchFilesInfo(string repoPath) => throw new NotSupportedException();

			public Task WriteGitIgnoreAsync(string repoPath, string templateName)
			{
				GitIgnoreCall = (repoPath, templateName);
				return Task.CompletedTask;
			}

			public Task WriteLicenseAsync(string repoPath, string templateName, string year, string organization, string project)
			{
				LicenseCall = (repoPath, templateName, year, organization, project);
				return Task.CompletedTask;
			}

			public Task WriteGitAttributesAsync(string repoPath, string templateName, string eol, string customRules) => throw new NotSupportedException();
		}

		private sealed class FakeGitConfigService(GitConfigInfo? globalConfig = null) : IGitConfigService
		{
			public bool GetGlobalConfigCalled { get; private set; }

			public Task<GitConfigInfo> GetGlobalConfigAsync(string? repoPath = null)
			{
				GetGlobalConfigCalled = true;
				return Task.FromResult(globalConfig ?? new GitConfigInfo());
			}

			public Task<GitConfigInfo> GetLocalConfigAsync(string repoPath) => throw new NotSupportedException();
			public Task SaveLocalConfigAsync(string repoPath, string name, string email) => throw new NotSupportedException();
			public Task SaveGlobalConfigAsync(string? repoPath, string name, string email) => throw new NotSupportedException();
		}

		private sealed class FakeFileSystemService(bool directoryExists) : IFileSystemService
		{
			public string? CreatedDirectory { get; private set; }

			public bool DirectoryExists(string path) => directoryExists;

			public Task CreateDirectoryAsync(string path)
			{
				CreatedDirectory = path;
				return Task.CompletedTask;
			}

			public bool FileExists(string path) => throw new NotSupportedException();
			public Task<string> ReadAllTextAsync(string path) => throw new NotSupportedException();
			public Task<string[]> ReadAllLinesAsync(string path) => throw new NotSupportedException();
			public Task<byte[]> ReadBytesAsync(string path, int maxCount) => throw new NotSupportedException();
			public Task WriteAllTextAsync(string path, string content) => throw new NotSupportedException();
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
