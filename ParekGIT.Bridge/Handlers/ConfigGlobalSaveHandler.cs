using ParekGIT.Bridge.Interfaces;
using ParekGIT.Core.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ConfigGlobalSaveHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitConfigService _configService;

		public string Action => "CONFIG_GLOBAL_SAVE";

		// Constructor
		public ConfigGlobalSaveHandler(PhotinoWindow window, IGitConfigService configService)
		{
			_window = window;
			_configService = configService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string name = payload.GetRequiredString("name");
			string email = payload.GetRequiredString("email");

			await _configService.SaveGlobalConfigAsync(null, name, email);

			// Response
			_window.SendIpc("CONFIG_GLOBAL_SAVED", new { success = true });
		}
	}
}
