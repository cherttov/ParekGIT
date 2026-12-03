using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record GitFileStatus
	{
		public GitFileStatus() { }

		[SetsRequiredMembers]
		public GitFileStatus(string statusCode, string path)
		{
			StatusCode = statusCode;
			Path = path;
		}

		public required string StatusCode { get; init; }
		public required string Path { get; init; }
	}
}
