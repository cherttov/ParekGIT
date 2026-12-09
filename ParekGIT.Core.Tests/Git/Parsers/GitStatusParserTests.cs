using ParekGIT.Core.Git.Parsers;

namespace ParekGIT.Core.Tests.Git.Parsers
{
	public class GitStatusParserTests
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
			var result = GitStatusParser.Parse(rawOutput!);

			// Assert
			Assert.Empty(result);
		}

		[Theory]
		[InlineData("\0")]
		[InlineData("\0\0\0")]
		public void Parse_OnlyNullTerminators_ReturnsEmpty(string rawOutput)
		{
			// Act
			var result = GitStatusParser.Parse(rawOutput);

			// Assert
			Assert.Empty(result);
		}

		[Fact]
		public void Parse_StandardPorcelainEntries_ParsesExactStatusCodesAndPaths()
		{
			// Arrange
			string raw =
				"M  src/Staged.cs\0" +
				" M src/Modified.cs\0" +
				"MM src/Both.cs\0" +
				"A  src/Added.cs\0" +
				" D src/Deleted.cs\0" +
				"?? src/Untracked.cs\0";

			// Act
			var result = GitStatusParser.Parse(raw).ToList();

			// Assert
			Assert.Equal(6, result.Count);
			Assert.Equal("M ", result[0].StatusCode);
			Assert.Equal("src/Staged.cs", result[0].Path);
			Assert.Equal(" M", result[1].StatusCode);
			Assert.Equal("src/Modified.cs", result[1].Path);
			Assert.Equal("MM", result[2].StatusCode);
			Assert.Equal("src/Both.cs", result[2].Path);
			Assert.Equal("A ", result[3].StatusCode);
			Assert.Equal("src/Added.cs", result[3].Path);
			Assert.Equal(" D", result[4].StatusCode);
			Assert.Equal("src/Deleted.cs", result[4].Path);
			Assert.Equal("??", result[5].StatusCode);
			Assert.Equal("src/Untracked.cs", result[5].Path);
		}

		[Fact]
		public void Parse_PathsWithSpacesAndSpecialCharacters_PreservesExactPath()
		{
			// Arrange
			string raw = "?? folder with spaces/my file (1).cs\0";

			// Act
			var result = GitStatusParser.Parse(raw);

			// Assert
			var file = Assert.Single(result);
			Assert.Equal("??", file.StatusCode);
			Assert.Equal("folder with spaces/my file (1).cs", file.Path);
		}

		[Fact]
		public void Parse_RenamedFiles_KeepsDestinationPathAndSkipsOriginalPathToken()
		{
			// Arrange
			string raw =
				"R  src/NewName.cs\0src/OldName.cs\0" +
				" R src/WorktreeNew.cs\0a.c\0" +
				" M src/AfterRename.cs\0";

			// Act
			var result = GitStatusParser.Parse(raw).ToList();

			// Assert
			Assert.Equal(3, result.Count);
			Assert.Equal("R ", result[0].StatusCode);
			Assert.Equal("src/NewName.cs", result[0].Path);
			Assert.Equal(" R", result[1].StatusCode);
			Assert.Equal("src/WorktreeNew.cs", result[1].Path);
			Assert.Equal(" M", result[2].StatusCode);
			Assert.Equal("src/AfterRename.cs", result[2].Path);
		}

		[Fact]
		public void Parse_CopiedFiles_KeepsDestinationPathAndSkipsSourcePathToken()
		{
			// Arrange
			string raw =
				"C  src/Copied.cs\0src/Original.cs\0" +
				" C src/WorktreeCopy.cs\0src/Source.cs\0";

			// Act
			var result = GitStatusParser.Parse(raw).ToList();

			// Assert
			Assert.Equal(2, result.Count);
			Assert.Equal("C ", result[0].StatusCode);
			Assert.Equal("src/Copied.cs", result[0].Path);
			Assert.Equal(" C", result[1].StatusCode);
			Assert.Equal("src/WorktreeCopy.cs", result[1].Path);
		}

		[Fact]
		public void Parse_TokensShorterThanFourCharacters_SkipsMalformedTokens()
		{
			// Arrange
			string raw = "??\0M \0A  \0 M valid.cs\0";

			// Act
			var result = GitStatusParser.Parse(raw);

			// Assert
			var file = Assert.Single(result);
			Assert.Equal(" M", file.StatusCode);
			Assert.Equal("valid.cs", file.Path);
		}
	}
}
