using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ConfigLocalSaveHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitConfigService _configService;

		public string Action => "CONFIG_LOCAL_SAVE";

		// Constructor
		public ConfigLocalSaveHandler(PhotinoWindow window, IGitConfigService configService)
		{
			_window = window;
			_configService = configService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string name = payload.GetRequiredString("name");
			string email = payload.GetRequiredString("email");

			await _configService.SaveLocalConfigAsync(repoPath, name, email);

			// Response
			_window.SendIpc("CONFIG_LOCAL_SAVED", new { success = true });
		}
	}
}
