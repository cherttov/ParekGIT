using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record GitAuthor
	{
		public GitAuthor() { }

		[SetsRequiredMembers]
		public GitAuthor(string name, string? email = null)
		{
			Name = name;
			Email = email ?? string.Empty;
		}

		public required string Name { get; init; }
		public string Email { get; init; } = string.Empty;
	}
}
