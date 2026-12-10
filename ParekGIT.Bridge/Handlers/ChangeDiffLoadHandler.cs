using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ChangeDiffLoadHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitStatusService _statusService;

		public string Action => "CHANGE_DIFF_LOAD";

		// Constructor
		public ChangeDiffLoadHandler(PhotinoWindow window, IGitStatusService statusService)
		{
			_window = window;
			_statusService = statusService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string filePath = payload.GetRequiredString("filePath");

			var diffText = await _statusService.GetFileDiffAsync(repoPath, filePath);

			// Response
			_window.SendIpc("CHANGE_DIFF_LOADED", new { diffText });
		}
	}
}
