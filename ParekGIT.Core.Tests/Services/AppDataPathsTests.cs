using ParekGIT.Core.Services;

namespace ParekGIT.Core.Tests.Services
{
	public class AppDataPathsTests
	{
		// Public tests
		[Fact]
		public void GetDirectories_CurrentPlatform_ReturnsRootedAppSpecificPaths()
		{
			// Arrange
			var paths = new AppDataPaths();

			// Act
			string configDir = paths.GetConfigDirectory();
			string databaseDir = paths.GetDatabaseDirectory();
			string settingsDir = paths.GetSettingsDirectory();
			string logDir = paths.GetLogDirectory();
			string themesDir = paths.GetThemesDirectory();

			// Assert
			Assert.True(Path.IsPathRooted(configDir));
			Assert.True(Path.IsPathRooted(databaseDir));
			Assert.True(Path.IsPathRooted(settingsDir));
			Assert.True(Path.IsPathRooted(logDir));
			Assert.True(Path.IsPathRooted(themesDir));
			Assert.StartsWith("ParekGIT", Path.GetFileName(configDir));
			Assert.StartsWith("ParekGIT", Path.GetFileName(databaseDir));
		}

		[Fact]
		public void GetSettingsAndSubdirectories_CurrentPlatform_DeriveFromBaseDirectories()
		{
			// Arrange
			var paths = new AppDataPaths();

			// Act
			string configDir = paths.GetConfigDirectory();
			string settingsDir = paths.GetSettingsDirectory();
			string themesDir = paths.GetThemesDirectory();
			string logDir = paths.GetLogDirectory();

			// Assert
			Assert.Equal(configDir, settingsDir);
			Assert.Equal(Path.Combine(configDir, "themes"), themesDir);
			Assert.Equal("logs", Path.GetFileName(logDir));
		}

		[Fact]
		public void GetConfigAndDatabaseDirectories_PlatformConvention_MatchesOperatingSystemLayout()
		{
			// Arrange
			var paths = new AppDataPaths();

			// Act
			string configDir = paths.GetConfigDirectory();
			string databaseDir = paths.GetDatabaseDirectory();
			string logDir = paths.GetLogDirectory();

			// Assert
			if (OperatingSystem.IsWindows())
			{
				string expectedParent = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
				Assert.Equal(expectedParent, Path.GetDirectoryName(configDir));
				Assert.Equal(configDir, databaseDir);
				Assert.Equal(Path.Combine(configDir, "logs"), logDir);
			}
			else if (OperatingSystem.IsMacOS())
			{
				string expectedParent = Path.Combine(
					Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
					"Library",
					"Application Support"
				);
				Assert.Equal(expectedParent, Path.GetDirectoryName(configDir));
				Assert.Equal(configDir, databaseDir);
				Assert.Equal(Path.Combine(configDir, "logs"), logDir);
			}
			else
			{
				Assert.StartsWith("ParekGIT", Path.GetFileName(Path.GetDirectoryName(logDir)));
			}
		}

		[Fact]
		public void GetAllDirectories_DefaultPaths_ReturnsDistinctRequiredDirectories()
		{
			// Arrange
			var paths = new AppDataPaths();

			// Act
			var allDirectories = paths.GetAllDirectories().ToList();

			// Assert
			Assert.Equal(allDirectories.Distinct().Count(), allDirectories.Count);
			Assert.Contains(paths.GetConfigDirectory(), allDirectories);
			Assert.Contains(paths.GetDatabaseDirectory(), allDirectories);
			Assert.Contains(paths.GetLogDirectory(), allDirectories);
			Assert.Contains(paths.GetThemesDirectory(), allDirectories);
		}
	}
}
