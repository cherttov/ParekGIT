using ParekGIT.Core.Git.Parsers;

namespace ParekGIT.Core.Tests.Git.Parsers
{
	public class GitHistoryParserTests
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
			var result = GitStashParser.Parse(rawOutput!);

			// Assert
			Assert.Empty(result);
		}

		[Fact]
		public void Parse_WipOnBranchMessage_ExtractsBranchName()
		{
			// Arrange
			string raw = Line("stash@{0}", "abc1234567", "WIP on main: 02832d6 Wrote 1st simple unit test");

			// Act
			var result = GitStashParser.Parse(raw);

			// Assert
			var stash = Assert.Single(result);
			Assert.Equal("stash@{0}", stash.Selector);
			Assert.Equal("abc1234567", stash.CommitHash);
			Assert.Equal("WIP on main: 02832d6 Wrote 1st simple unit test", stash.Message);
			Assert.Equal("main", stash.BranchName);
		}

		[Fact]
		public void Parse_OnBranchWithNestedNameAndColons_ExtractsBranchBeforeFirstColon()
		{
			// Arrange
			string raw = Line("stash@{1}", "def8901234", "On feature/auth-v2: feat: save token: draft");

			// Act
			var result = GitStashParser.Parse(raw);

			// Assert
			var stash = Assert.Single(result);
			Assert.Equal("stash@{1}", stash.Selector);
			Assert.Equal("def8901234", stash.CommitHash);
			Assert.Equal("On feature/auth-v2: feat: save token: draft", stash.Message);
			Assert.Equal("feature/auth-v2", stash.BranchName);
		}

		[Fact]
		public void Parse_NonStandardMessagePrefix_SetsEmptyBranchName()
		{
			// Arrange
			string raw = Line("stash@{0}", "111222333", "Custom standalone stash message");

			// Act
			var result = GitStashParser.Parse(raw);

			// Assert
			var stash = Assert.Single(result);
			Assert.Equal("Custom standalone stash message", stash.Message);
			Assert.Equal(string.Empty, stash.BranchName);
		}

		[Fact]
		public void Parse_MessageContainingUnitSeparator_PreservesFullMessage()
		{
			// Arrange
			string raw = Line("stash@{0}", "444555666", "On dev: part1\x1fpart2");

			// Act
			var result = GitStashParser.Parse(raw);

			// Assert
			var stash = Assert.Single(result);
			Assert.Equal("On dev: part1\x1fpart2", stash.Message);
			Assert.Equal("dev", stash.BranchName);
		}

		[Fact]
		public void Parse_MultipleStashesAndMalformedLines_TrimsValidAndSkipsInvalid()
		{
			// Arrange
			string raw = string.Join("\r\n",
				"malformed-line",
				"stash@{0}\x1fmissing-message",
				Line("  stash@{0}  ", "  aaa111  ", "  WIP on main: init  "),
				Line("stash@{1}", "bbb222", "On release/1.0: hotfix")
			);

			// Act
			var result = GitStashParser.Parse(raw).ToList();

			// Assert
			Assert.Equal(2, result.Count);
			Assert.Equal("stash@{0}", result[0].Selector);
			Assert.Equal("aaa111", result[0].CommitHash);
			Assert.Equal("main", result[0].BranchName);
			Assert.Equal("stash@{1}", result[1].Selector);
			Assert.Equal("release/1.0", result[1].BranchName);
		}

		// Private helpers
		private static string Line(string selector, string hash, string message) =>
			$"{selector}\x1f{hash}\x1f{message}";
	}
}
