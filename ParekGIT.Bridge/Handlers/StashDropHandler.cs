using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class StashDropHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitStashService _stashService;

		public string Action => "STASH_DROP";

		// Constructor
		public StashDropHandler(PhotinoWindow window, IGitStashService stashService)
		{
			_window = window;
			_stashService = stashService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string selector = payload.GetRequiredString("selector");

			await _stashService.StashDropAsync(repoPath, selector);

			// Response
			_window.SendIpc("STASH_DROPPED", new { success = true });
		}
	}
}
