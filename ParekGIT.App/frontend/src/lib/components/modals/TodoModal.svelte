<script>
	import { untrack } from "svelte";
	import Modal from "../Modal.svelte";
	import CustomScrollbar from "../CustomScrollbar.svelte";
	import { todos } from "../../stores/todos.svelte";
	import { saveTodos } from "../../ipc/commands";

	let { open = false, onclose } = $props();
	let task = $state("");
	let draft = $state([]);
	let listEl = $state(null);
	let inputEl;

	const canAdd = $derived(task.trim() !== "");

	$effect(() => {
		if (!open) return;
		task = "";
		draft = untrack(() => $state.snapshot(todos.list));
		const t = setTimeout(() => inputEl.focus(), 100);
		return () => clearTimeout(t);
	});

	function addTask() {
		if (!canAdd) return;
		draft.push({ taskLabel: task.trim(), isCompleted: false });
		task = "";
		inputEl.focus();
	}

	function removeTask(index) {
		draft.splice(index, 1);
	}

	function confirm() {
		const list = $state.snapshot(draft);
		todos.list = list;
		saveTodos(list);
		onclose?.();
	}

	function handleKeydown(e) {
		if (e.key === "Enter" && !e.isComposing) addTask();
	}
</script>

<Modal
	{open}
	title="To Do List"
	confirmText="Save"
	bodyStyle="padding: 0; gap: 0"
	onconfirm={confirm}
	{onclose}
>
	<div class="scroll-wrapper list-wrapper">
		<div class="new-row">
			<input type="text" class="ui-input" placeholder="Add new task (press enter or +)"
				bind:value={task} bind:this={inputEl} onkeydown={handleKeydown} />
			<button class="ui-btn ui-btn-ghost save-btn" disabled={!canAdd} onclick={addTask}>+</button>
		</div>

		<div class="scroll-container" bind:this={listEl}>
			{#if draft.length === 0}
				<div class="empty-state">No todos in this repository</div>
			{:else}
				{#each draft as item, i (item)}
					<div class="todo-row">
						<input type="checkbox" class="ui-checkbox" bind:checked={item.isCompleted} />
						<span class="todo-label" class:done={item.isCompleted}>{item.taskLabel}</span>
						<button class="remove-btn" onclick={() => removeTask(i)}>&times;</button>
					</div>
				{/each}
			{/if}
		</div>
		
		<CustomScrollbar container={listEl}></CustomScrollbar>
	</div>
</Modal>

<style>
	.list-wrapper {
		max-height: 400px;
	}

	.new-row {
		display: flex;
		gap: 8px;
		padding: 8px;
		border-bottom: 1px solid var(--border-color);
	}

	.new-row :global(.ui-input) {
		flex: 1;
		min-width: 0;
	}

	.empty-state {
		padding: 12px 8px;
		color: var(--text-muted);
		font-size: 13px;
		text-align: center;
	}

	.todo-row {
		display: flex;
		align-items: center;
		gap: 8px;
		padding: 4px 8px;
		transition: background-color 0.1s ease;
	}

	.todo-row:hover {
		background-color: var(--bg-hover);
	}

	.todo-label {
		flex: 1;
		font-size: 13px;
		white-space: nowrap;
		overflow: hidden;
		text-overflow: ellipsis;
		padding: 5px 0;
		transition: color 0.2s ease;
		-webkit-font-smoothing: antialiased;
	}

	.todo-label.done {
		text-decoration: line-through;
		color: var(--text-muted);
	}

	.save-btn {
		padding: 4px 8px;
		font-size: 12px;
	}

	.save-btn:hover {
		background-color: var(--accent-hover);
		border-color: var(--accent-hover);
		color: var(--accent-text-hover);
	}

	.remove-btn {
		background: transparent;
		border: none;
		color: var(--text-muted);
		font-size: 18px;
		padding: 0 4px;
		transition: color 0.1s ease;
	}

	.remove-btn:hover:not(:disabled) {
		color: var(--diff-remove-text);
	}

	.remove-btn:disabled {
		opacity: 0.3;
		pointer-events: none;
	}
</style>