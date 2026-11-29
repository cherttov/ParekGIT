using ParekGIT.Bridge.Interfaces;
using ParekGIT.Core.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ChangeDiscardHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitWorkingTreeService _workingTreeService;

		public string Action => "CHANGE_DISCARD";

		// Constructor
		public ChangeDiscardHandler(PhotinoWindow window, IGitWorkingTreeService workingTreeService)
		{
			_window = window;
			_workingTreeService = workingTreeService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string filePath = payload.GetRequiredString("filePath");

			await _workingTreeService.DiscardChangeAsync(repoPath, filePath);

			// Response
			_window.SendIpc("CHANGE_DISCARDED", new { success = true });
		}
	}
}
