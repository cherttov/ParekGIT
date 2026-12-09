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
			var result = GitBranchParser.Parse(rawOutput!);

			Assert.Empty(result);
		}
		
		// Private helpers
		private static string Line(string fullRef, string shortName, string head, string upstream, string hash) =>
			$"{fullRef}\x1f{shortName}\x1f{head}\x1f{upstream}\x1f{hash}";
	}
}
