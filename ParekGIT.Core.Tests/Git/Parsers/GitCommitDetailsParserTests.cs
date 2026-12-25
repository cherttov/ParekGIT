using ParekGIT.Core.Git.Parsers;

namespace ParekGIT.Core.Tests.Git.Parsers
{
	public class GitCommitDetailsParserTests
	{
		// Public tests
		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("   \t  ")]
		[InlineData("\r\n\n\r\n")]
		public void Parse_NullEmptyOrWhitespace_ReturnsUnknownAuthorAndEmptyFiles(string? rawOutput)
		{
			// Act
			var result = GitCommitDetailsParser.Parse(rawOutput!);

			// Assert
			Assert.Equal("Unknown", result.Author.Name);
			Assert.Equal(string.Empty, result.Author.Email);
			Assert.Equal(string.Empty, result.Message);
			Assert.Empty(result.Files);
		}

		[Fact]
		public void Parse_HeaderOnlyWithoutFiles_ReturnsAuthorAndMessageWithEmptyFiles()
		{
			// Arrange
			string raw = "  Jane Doe  \x1f  jane@example.com  \x1f  Initial empty commit  ";

			// Act
			var result = GitCommitDetailsParser.Parse(raw);

			// Assert
			Assert.Equal("Jane Doe", result.Author.Name);
			Assert.Equal("jane@example.com", result.Author.Email);
			Assert.Equal("Initial empty commit", result.Message);
			Assert.Empty(result.Files);
		}

		[Fact]
		public void Parse_HeaderWithoutDelimiter_ReturnsAuthorAndEmptyEmailAndMessage()
		{
			// Arrange
			string raw = "Jane Doe\nM\tsrc/Program.cs";

			// Act
			var result = GitCommitDetailsParser.Parse(raw);

			// Assert
			Assert.Equal("Jane Doe", result.Author.Name);
			Assert.Equal(string.Empty, result.Author.Email);
			Assert.Equal(string.Empty, result.Message);
			var file = Assert.Single(result.Files);
			Assert.Equal("M", file.StatusCode);
			Assert.Equal("src/Program.cs", file.Path);
		}

		[Fact]
		public void Parse_MessageContainingUnitSeparator_PreservesFullMessage()
		{
			// Arrange
			string raw = "Jane Doe\u001fjane@example.com\u001ffix: part1\x1fpart2";

			// Act
			var result = GitCommitDetailsParser.Parse(raw);

			// Assert
			Assert.Equal("Jane Doe", result.Author.Name);
			Assert.Equal("jane@example.com", result.Author.Email);
			Assert.Equal("fix: part1\x1fpart2", result.Message);
		}

		[Fact]
		public void Parse_CommitWithChangedFiles_ParsesStatusCodesAndPaths()
		{
			// Arrange
			string raw = string.Join("\r\n",
				"Parek4Life\u001fparek@example.com\u001ffeat: add parsers",
				"",
				"A\tsrc/NewFile.cs",
				"M\tsrc/ExistingFile.cs",
				"D\tsrc/RemovedFile.cs"
			);

			// Act
			var result = GitCommitDetailsParser.Parse(raw);

			// Assert
			Assert.Equal("Parek4Life", result.Author.Name);
			Assert.Equal("parek@example.com", result.Author.Email);
			Assert.Equal("feat: add parsers", result.Message);
			Assert.Equal(3, result.Files.Count);
			Assert.Equal("A", result.Files[0].StatusCode);
			Assert.Equal("src/NewFile.cs", result.Files[0].Path);
			Assert.Equal("M", result.Files[1].StatusCode);
			Assert.Equal("src/ExistingFile.cs", result.Files[1].Path);
			Assert.Equal("D", result.Files[2].StatusCode);
			Assert.Equal("src/RemovedFile.cs", result.Files[2].Path);
		}

		[Fact]
		public void Parse_RenamedAndCopiedFiles_UsesDestinationPath()
		{
			// Arrange
			string raw = string.Join("\n",
				"Parek4Life\x1fparek@example.com\x1frefactor: rename and copy",
				"R100\tsrc/OldName.cs\tsrc/NewName.cs",
				"C085\tsrc/Source.cs\tsrc/Copy.cs"
			);

			// Act
			var result = GitCommitDetailsParser.Parse(raw);

			// Assert
			Assert.Equal(2, result.Files.Count);
			Assert.Equal("R100", result.Files[0].StatusCode);
			Assert.Equal("src/NewName.cs", result.Files[0].Path);
			Assert.Equal("C085", result.Files[1].StatusCode);
			Assert.Equal("src/Copy.cs", result.Files[1].Path);
		}

		[Fact]
		public void Parse_FileLinesWithoutTab_SkipsMalformedLines()
		{
			// Arrange
			string raw = string.Join("\n",
				"Parek4Life\x1fparek@example.com\x1ffix: minor update",
				"malformed line without tab",
				"M\tsrc/Valid.cs"
			);

			// Act
			var result = GitCommitDetailsParser.Parse(raw);

			// Assert
			var file = Assert.Single(result.Files);
			Assert.Equal("M", file.StatusCode);
			Assert.Equal("src/Valid.cs", file.Path);
		}
	}
}
