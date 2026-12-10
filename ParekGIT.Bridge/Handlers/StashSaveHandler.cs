using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class StashSaveHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitStashService _stashService;

		public string Action => "STASH_SAVE";

		// Constructor
		public StashSaveHandler(PhotinoWindow window, IGitStashService stashService)
		{
			_window = window;
			_stashService = stashService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string message = payload.GetOptionalString("message");
			List<string> files = payload.GetRequiredStringList("files");

			await _stashService.StashSaveAsync(repoPath, message, files);

			// Response
			_window.SendIpc("STASH_SAVED", new { success = true });
		}
	}
}
