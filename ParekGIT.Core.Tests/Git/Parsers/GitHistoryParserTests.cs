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
		[InlineData("\r\n\x1e  \r\n")]
		public void Parse_NullEmptyOrWhitespace_ReturnsEmpty(string? rawOutput)
		{
			// Act
			var result = GitHistoryParser.Parse(rawOutput!);

			// Assert
			Assert.Empty(result);
		}

		[Fact]
		public void Parse_CommitWithoutDescription_ReturnsEmptyDescriptionAndParsedFields()
		{
			// Arrange
			long timestamp = 1700000000;
			string raw = Record("abc1234", "Initial commit", "", "Jane Doe", "jane@example.com", "2 hours ago",
			timestamp.ToString());

			// Act
			var result = GitHistoryParser.Parse(raw);

			// Assert
			var commit = Assert.Single(result);
			Assert.Equal("abc1234", commit.Hash);
			Assert.Equal("Initial commit", commit.Message);
			Assert.Equal(string.Empty, commit.Description);
			Assert.Equal("Jane Doe", commit.Author.Name);
			Assert.Equal("jane@example.com", commit.Author.Email);
			Assert.Equal("2 hours ago", commit.TimeAgo);
			Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(timestamp).LocalDateTime, commit.CommitDate);
		}

		[Fact]
		public void Parse_CommitWithMultilineDescription_PreservesInternalNewlinesAndTrimsOuter()
		{
			// Arrange
			string body = "- description sent by backend\n- styled rows\n\nExtra paragraph\n";
			string raw = Record("7cdd086", "Added commit details modal", body, "Parek4Life", "parek@example.com",
			"2 days ago", "1798042869");

			// Act
			var result = GitHistoryParser.Parse(raw);

			// Assert
			var commit = Assert.Single(result);
			Assert.Equal("- description sent by backend\n- styled rows\n\nExtra paragraph", commit.Description);
		}

		[Fact]
		public void Parse_MultipleCommitsAndMalformedRecords_TrimsValidAndSkipsInvalid()
		{
			// Arrange
			string raw = string.Join("\n",
				"malformed-record\x1e",
				"only\x1fthree\x1ffields\x1e",
				Record("badtime", "msg", "", "Jane", "jane@example.com", "now", "not-a-unix-timestamp"),
				Record("  aaa111  ", "  feat: first  ", "  body 1  ", "  Jane  ", "  jane@example.com  ", "  1 hour ago  ", "  1700000100  "),
				Record("bbb222", "fix: second", "", "John", "john@example.com", "5 mins ago", "1700000200")
			);

			// Act
			var result = GitHistoryParser.Parse(raw).ToList();

			// Assert
			Assert.Equal(2, result.Count);
			Assert.Equal("aaa111", result[0].Hash);
			Assert.Equal("feat: first", result[0].Message);
			Assert.Equal("body 1", result[0].Description);
			Assert.Equal("Jane", result[0].Author.Name);
			Assert.Equal("jane@example.com", result[0].Author.Email);
			Assert.Equal("1 hour ago", result[0].TimeAgo);
			Assert.Equal("bbb222", result[1].Hash);
			Assert.Equal(string.Empty, result[1].Description);
		}

		// Private helpers
		private static string Record(string hash, string message, string description, string authorName, string authorEmail,
			string timeAgo, string timestamp) =>
				$"{hash}\x1f{message}\x1f{description}\x1f{authorName}\x1f{authorEmail}\x1f{timeAgo}\x1f{timestamp}\x1e";
	}
}
