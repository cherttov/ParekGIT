using System.Diagnostics.CodeAnalysis;

namespace ParekGIT.Core.Models
{
	public record GitConfigInfo
	{
		public GitConfigInfo() { }

		[SetsRequiredMembers]
		public GitConfigInfo(string? name, string? email)
		{
			Name = name ?? string.Empty;
			Email = email ?? string.Empty;
		}

		public string Name { get; init; } = string.Empty;
		public string Email { get; init; } = string.Empty;
	}
}
