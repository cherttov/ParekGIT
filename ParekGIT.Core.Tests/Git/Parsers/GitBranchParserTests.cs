using ParekGIT.Core.Git.Parsers;

namespace ParekGIT.Core.Tests.Git.Parsers
{
	public class GitBranchParserTests
	{
		// Public tests
		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("   \t  ")]
		[InlineData("\r\n\n\r\n")]
		public void Parse_NullEmptyOrWhitespace_ReturnsEmpty(string? rawOutput)
		{
			// Act
			var result = GitBranchParser.Parse(rawOutput!);

			// Assert
			Assert.Empty(result);
		}

		[Fact]
		public void Parse_CurrentLocalBranchWithUpstream_ParsesAllProperties()
		{
			// Arrange
			string raw = Line("refs/heads/main", "main", "*", "origin/main", "02832d6541578b481033a0a27bd34e4e285d8cdb");

			// Act
			var result = GitBranchParser.Parse(raw);

			// Assert
			var branch = Assert.Single(result);
			Assert.Equal("main", branch.Name);
			Assert.True(branch.IsCurrent);
			Assert.False(branch.IsRemote);
			Assert.False(branch.IsDetached);
			Assert.Equal("origin/main", branch.RemoteBranch);
			Assert.Equal("02832d6541578b481033a0a27bd34e4e285d8cdb", branch.TargetCommitHash);
		}

		[Fact]
		public void Parse_NonCurrentLocalBranchWithoutUpstream_SetsDefaults()
		{
			// Arrange
			string raw = Line("refs/heads/feature/ui", "feature/ui", " ", "", "abc1234567890");

			// Act
			var result = GitBranchParser.Parse(raw);

			// Assert
			var branch = Assert.Single(result);
			Assert.Equal("feature/ui", branch.Name);
			Assert.False(branch.IsCurrent);
			Assert.False(branch.IsRemote);
			Assert.False(branch.IsDetached);
			Assert.Equal(string.Empty, branch.RemoteBranch);
			Assert.Equal("abc1234567890", branch.TargetCommitHash);
		}

		[Fact]
		public void Parse_DetachedHeadWithShortHash_FormatsDisplayNameWithFullHash()
		{
			// Arrange
			string raw = Line("(HEAD detached at abc12)", "(HEAD detached at abc12)", "*", "", "abc12");

			// Act
			var result = GitBranchParser.Parse(raw);

			// Assert
			var branch = Assert.Single(result);
			Assert.Equal("(detached at abc12)", branch.Name);
			Assert.True(branch.IsCurrent);
			Assert.True(branch.IsDetached);
		}

		[Fact]
		public void Parse_RemoteHeadSymbolicRef_SkipsRemoteHead()
		{
			// Arrange
			string raw = string.Join("\n",
				Line("refs/heads/main", "main", "*", "origin/main", "1111111"),
				Line("refs/remotes/origin/HEAD", "origin/HEAD", "", "", "1111111"),
				Line("refs/remotes/origin/dev", "origin/dev", "", "", "2222222")
			);

			// Act
			var result = GitBranchParser.Parse(raw).ToList();

			// Assert
			Assert.Equal(2, result.Count);
			Assert.Equal("main", result[0].Name);
			Assert.Equal("origin/dev", result[1].Name);
			Assert.True(result[1].IsRemote);
		}

		[Fact]
		public void Parse_RemoteBranchesMatchingLocalBranches_FiltersOutDuplicatesIncludingNestedSlashes()
		{
			// Arrange
			string raw = string.Join("\r\n",
				Line("refs/heads/main", "main", "*", "origin/main", "1111111"),
				Line("refs/heads/feature/login", "feature/login", "", "origin/feature/login", "2222222"),
				Line("refs/remotes/origin/main", "origin/main", "", "", "1111111"),
				Line("refs/remotes/origin/feature/login", "origin/feature/login", "", "", "2222222"),
				Line("refs/remotes/origin/feature/signup", "origin/feature/signup", "", "", "3333333")
			);

			// Act
			var result = GitBranchParser.Parse(raw).ToList();

			// Assert
			Assert.Equal(3, result.Count);
			Assert.Equal("main", result[0].Name);
			Assert.Equal("feature/login", result[1].Name);
			Assert.Equal("origin/feature/signup", result[2].Name);
			Assert.True(result[2].IsRemote);
		}

		[Fact]
		public void Parse_MalformedLinesAndPaddedFields_SkipsInvalidAndTrimsValid()
		{
			// Arrange
			string raw = string.Join("\n",
				"invalid-line",
				"only\x1ffour\x1fparts\x1fhere",
				"too\x1fmany\x1fparts\x1fin\x1fthis\x1fline",
				Line("  refs/heads/dev  ", "  dev  ", " * ", "  origin/dev  ", "  9999999  ")
			);

			// Act
			var result = GitBranchParser.Parse(raw);

			// Assert
			var branch = Assert.Single(result);
			Assert.Equal("dev", branch.Name);
			Assert.True(branch.IsCurrent);
			Assert.Equal("origin/dev", branch.RemoteBranch);
			Assert.Equal("9999999", branch.TargetCommitHash);
		}

		// Private helpers
		private static string Line(string fullRef, string shortName, string head, string upstream, string hash) =>
			$"{fullRef}\x1f{shortName}\x1f{head}\x1f{upstream}\x1f{hash}";
	}
}
