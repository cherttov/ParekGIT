using ParekGIT.Bridge.Interfaces;
using ParekGIT.Data.Models;
using Photino.NET;
using System.Text.Json;
using ParekGIT.Data.Interfaces;
using ParekGIT.Bridge.Ipc;

namespace ParekGIT.Bridge.Handlers
{
	internal sealed class TodoSaveHandler : IMessageHandler
	{
		private readonly PhotinoWindow _window;
		private readonly ITodoStore _todoStore;

		public string Action => "TODO_SAVE";

		// Constructor
		public TodoSaveHandler(PhotinoWindow window, ITodoStore todoStore)
		{
			_window = window;
			_todoStore = todoStore;
		}

		public async Task ExecuteAsync(JsonElement payload)
		{
			string repoPath = payload.GetRequiredString("repoPath");
			string branchName = payload.GetRequiredString("branchName");
								 
			JsonSerializerOptions options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
			List<TodoItem> newTodos = payload.GetRequiredProperty("todos").Deserialize<List<TodoItem>>(options)
				?? new List<TodoItem>();

			await _todoStore.SaveBranchTodosAsync(repoPath, branchName, newTodos);

			// Response
			_window.SendIpc("TODO_SAVED", new { success = true });
		}
	}
}
