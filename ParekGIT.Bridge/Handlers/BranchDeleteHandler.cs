using ParekGIT.Bridge.Interfaces;
using ParekGIT.Bridge.Ipc;
using ParekGIT.Bridge.Ipc.Models;
using ParekGIT.Core.Interfaces.Git;
using ParekGIT.Data.Interfaces;
using Photino.NET;
using System.Text.Json;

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
			string repoPath = payload.GetRequiredString("repoPath");
			string branchName = payload.GetRequiredString("branchName");
			bool isRemote = payload.GetOptionalBool("isRemote");

			// Catch "not fully merged" exception
			try
			{
				if (isRemote)
				{
					int slashIndex = branchName.IndexOf('/');
					if (slashIndex < 0 || slashIndex == branchName.Length - 1)
						throw new IpcPayloadException("branchName", "expected '<remote>/<branch>' for a remote delete");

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
				// Request ("multiple" is temporary)
				_window.SendIpc("BRANCH_FORCE_DELETE_REQUESTED", new {
					branchName,
					remoteBranchName = isRemote ? branchName : null,
					unmergedCount = "multiple" // TEMPORARY
				});
				return;
			}

			// Response
			_window.SendIpc("BRANCH_DELETED", new { repoPath, branchName });
		}
	}
}
