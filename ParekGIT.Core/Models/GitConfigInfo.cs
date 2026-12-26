namespace ParekGIT.Core.Models
{
	public record GitConfigInfo
	{
		public GitConfigInfo() { }

		public GitConfigInfo(string? name, string? email = null)
		{
			Name = name ?? string.Empty;
			Email = email ?? string.Empty;
		}

		public string Name { get; init; } = string.Empty;
		public string Email { get; init; } = string.Empty;
	}
}
