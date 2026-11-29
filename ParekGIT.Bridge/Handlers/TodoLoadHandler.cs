using ParekGIT.Bridge.Interfaces;
using ParekGIT.Data.Interfaces;
using ParekGIT.Data.Models;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Bridge.Ipc;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class TodoLoadHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly ITodoStore _todoStore;

		public string Action => "TODO_LOAD";

		// Constructor
		public TodoLoadHandler(PhotinoWindow window, ITodoStore todoStore)
		{
			_window = window;
			_todoStore = todoStore;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string branchName = payload.GetRequiredString("branchName");
								 
			IEnumerable<TodoItem> todos = await _todoStore.GetBranchTodosAsync(repoPath, branchName);

			// Response
			_window.SendIpc("TODO_LOADED", new { todos });
		}
	}
}
