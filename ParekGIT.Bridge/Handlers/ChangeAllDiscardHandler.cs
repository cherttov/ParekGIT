using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ChangeAllDiscardHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitWorkingTreeService _workingTreeService;

		public string Action => "CHANGE_ALL_DISCARD";

		// Constructor
		public ChangeAllDiscardHandler(PhotinoWindow window, IGitWorkingTreeService workingTreeService)
		{
			_window = window;
			_workingTreeService = workingTreeService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");

			await _workingTreeService.DiscardAllChangesAsync(repoPath);

			// Response
			_window.SendIpc("CHANGE_ALL_DISCARDED", new { success = true });
		}
	}
}
