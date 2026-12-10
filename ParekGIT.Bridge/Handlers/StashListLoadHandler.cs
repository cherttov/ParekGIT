using ParekGIT.Bridge.Interfaces;
using ParekGIT.Core.Models;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class StashListLoadHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitStashService _stashService;

		public string Action => "STASH_LIST_LOAD";

		// Constructor
		public StashListLoadHandler(PhotinoWindow window, IGitStashService stashService)
		{
			_window = window;
			_stashService = stashService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");

			IEnumerable<GitStash> stashes = await _stashService.GetStashesAsync(repoPath);

			// Response
			_window.SendIpc("STASH_LIST_LOADED", new { stashes });
		}
	}
}
