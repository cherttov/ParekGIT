using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc.Models;
using ParekGIT.Core.Interfaces;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Data.Interfaces;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class BranchDeleteHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly IGitBranchService _branchService;
		private readonly ITodoStore _todoStore;

		public string Action => "BRANCH_DELETE";

		// Constructor
		public BranchDeleteHandler(PhotinoWindow window, IGitBranchService branchService, ITodoStore todoStore)
		{
			_window = window;
			_branchService = branchService;
			_todoStore = todoStore;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetProperty("repoPath").GetString()
							  ?? throw new IpcPayloadException("repoPath");

			string branchName = payload.GetProperty("branchName").GetString()
							  ?? throw new IpcPayloadException("branchName");

			bool isRemote = payload.TryGetProperty("isRemote", out var isRemoteProp) && isRemoteProp.GetBoolean();

			// Catch "not fully merged" exception
			try
			{
				if (isRemote)
				{
					int slashIndex = branchName.IndexOf('/');
					if (slashIndex < 0) { throw new IpcPayloadException("branchName", "expected '<remote>/<branch>' for a remote delete"); }

					await _branchService.DeleteRemoteBranchAsync(repoPath, branchName[..slashIndex], branchName[(slashIndex + 1)..]);
				}
				else
				{
					await _branchService.DeleteBranchAsync(repoPath, branchName);
					await _todoStore.DeleteBranchTodosAsync(repoPath, branchName);
				}
			}
			catch (Exception ex) when (ex.Message.Contains("not fully merged", StringComparison.OrdinalIgnoreCase))
			{
				// Request
				var request = IpcMessage.Create("BRANCH_FORCE_DELETE_REQUESTED", new
				{
					branchName,
					remoteBranchName = isRemote ? branchName : null,
					unmergedCount = "multiple" // TEMPORARY
				});
				_window.SendWebMessage(JsonSerializer.Serialize(request));
				return;
			}

			// Response
			var response = IpcMessage.Create("BRANCH_DELETED", new
			{
				repoPath,
				branchName
			});
			_window.SendWebMessage(JsonSerializer.Serialize(response));
		}
	}
}
