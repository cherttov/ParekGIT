using ParekGIT.Bridge.Interfaces;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ConfigGlobalLoadHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitConfigService _configService;

		public string Action => "CONFIG_GLOBAL_LOAD";

		// Constructor
		public ConfigGlobalLoadHandler(PhotinoWindow window, IGitConfigService configService)
		{
			_window = window;
			_configService = configService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			GitConfigInfo globalConfig = await _configService.GetGlobalConfigAsync(null);

			// Response
			_window.SendIpc("CONFIG_GLOBAL_LOADED", new
			{
				globalName = globalConfig.Name,
				globalEmail = globalConfig.Email
			});
		}
	}
}
