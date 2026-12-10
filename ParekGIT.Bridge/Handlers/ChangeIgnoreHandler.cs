using ParekGIT.Bridge.Ipc.Models;
using ParekGIT.Bridge.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Core.Interfaces.Git;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class ChangeIgnoreHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitWorkingTreeService _workingTreeService;

		public string Action => "CHANGE_IGNORE";

		// Constructor
		public ChangeIgnoreHandler(PhotinoWindow window, IGitWorkingTreeService workingTreeService)
		{
			_window = window;
			_workingTreeService = workingTreeService;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string filePath = payload.GetRequiredString("filePath");
			string ignoreType = payload.GetRequiredString("ignoreType");

			switch (ignoreType)
			{
				case "file":
					await _workingTreeService.IgnoreFileAsync(repoPath, filePath);
					break;

				case "folder":
					await _workingTreeService.IgnoreFolderAsync(repoPath, filePath);
					break;

				case "extension":
					await _workingTreeService.IgnoreExtensionAsync(repoPath, filePath);
					break;
				default:
					throw new IpcPayloadException("ignoreType", $"unrecognized value '{ignoreType}'");
			}

			// Response
			_window.SendIpc("CHANGE_IGNORED", new { repoPath });
		}
	}
}
