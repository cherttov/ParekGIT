using ParekGIT.Core.Git.Parsers;

namespace ParekGIT.Core.Tests.Git.Parsers
{
	public class GitConfigParserTests
	{
		// Public tests
		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("   \t  ")]
		[InlineData("\r\n\n\r\n")]
		public void Parse_NullEmptyOrWhitespace_ReturnsEmptyConfig(string? rawOutput)
		{
			// Act
			var result = GitConfigParser.Parse(rawOutput!);

			// Assert
			Assert.Equal(string.Empty, result.Name);
			Assert.Equal(string.Empty, result.Email);
		}

		[Fact]
		public void Parse_ValidNameAndEmail_ParsesBothIncludingSpacesInName()
		{
			// Arrange
			string raw = "user.name John Ronald Reuel Tolkien\r\nuser.email jrrt@middleearth.org";

			// Act
			var result = GitConfigParser.Parse(raw);

			// Assert
			Assert.Equal("John Ronald Reuel Tolkien", result.Name);
			Assert.Equal("jrrt@middleearth.org", result.Email);
		}

		[Fact]
		public void Parse_OnlyUserName_SetsNameAndLeavesEmailEmpty()
		{
			// Arrange
			string raw = "user.name Parek4Life";

			// Act
			var result = GitConfigParser.Parse(raw);

			// Assert
			Assert.Equal("Parek4Life", result.Name);
			Assert.Equal(string.Empty, result.Email);
		}

		[Fact]
		public void Parse_OnlyUserEmail_SetsEmailAndLeavesNameEmpty()
		{
			// Arrange
			string raw = "user.email parek@example.com";

			// Act
			var result = GitConfigParser.Parse(raw);

			// Assert
			Assert.Equal(string.Empty, result.Name);
			Assert.Equal("parek@example.com", result.Email);
		}

		[Fact]
		public void Parse_DuplicateKeys_LastOccurrenceWins()
		{
			// Arrange
			string raw = string.Join("\n",
				"user.name Global Name",
				"user.email global@example.com",
				"user.name Local Override",
				"user.email local@example.com"
			);

			// Act
			var result = GitConfigParser.Parse(raw);

			// Assert
			Assert.Equal("Local Override", result.Name);
			Assert.Equal("local@example.com", result.Email);
		}

		[Fact]
		public void Parse_UnrelatedKeysAndMalformedLines_IgnoresInvalidEntries()
		{
			// Arrange
			string raw = string.Join("\n",
				"user.name",
				"core.autocrlf true",
				"user.signingkey ABC123",
				"USER.NAME WrongCase",
				"user.email valid@example.com  "
			);

			// Act
			var result = GitConfigParser.Parse(raw);

			// Assert
			Assert.Equal(string.Empty, result.Name);
			Assert.Equal("valid@example.com", result.Email);
		}
	}
}
