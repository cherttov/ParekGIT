<script>
	import Modal from "../Modal.svelte";
	import CustomScrollbar from "../CustomScrollbar.svelte";
	import { stashes } from "../../stores/stashes.svelte";
	import { changes } from "../../stores/changes.svelte";
	import { loadStashes, saveStash, popStash, dropStash } from "../../ipc/commands";

	let { open = false, onclose } = $props();
	let message = $state("");
	let listEl = $state(null);
	let inputEl;

	const canSave = $derived(changes.checkedPaths.length > 0);

	$effect(() => {
		if (!open) return;
		message = "";
		stashes.reset();
		loadStashes();
		const t = setTimeout(() => inputEl.focus(), 100);
		return () => clearTimeout(t);
	});

	function displayMessage(raw) {
		const i = raw.indexOf(": ");
		return i >= 0 ? raw.slice(i + 2) : raw;
	}

	function save() {
		if (!canSave) return;
		saveStash(message.trim(), $state.snapshot(changes.checkedPaths));
		message = "";
	}

	function handleKeydown(e) {
		if (e.key === "Enter" && !e.isComposing) save();
	}
</script>

<Modal
	{open}
	title="Stashes"
	confirmText={null}
	cancelText="Close"
	bodyStyle="padding: 0; gap: 0"
	{onclose}
>
	<div class="scroll-wrapper list-wrapper">
		<div class="new-row">
			<input type="text" class="ui-input" placeholder="Stash message (optional)"
				bind:value={message} bind:this={inputEl} onkeydown={handleKeydown} />
			<button class="ui-btn ui-btn-ghost save-btn" disabled={!canSave} onclick={save}>Stash</button>
		</div>

		<div class="scroll-container" bind:this={listEl}>
			{#if stashes.loaded && stashes.list.length === 0}
				<div class="empty-state">No stashes in this repository</div>
			{:else}
				{#each stashes.list as stash (stash.commitHash)}
					<div class="stash-row">
						<div class="stash-info">
							<div class="stash-message">{displayMessage(stash.message)}</div>
							<div class="stash-meta">
								<span class="stash-branch">{stash.branchName}</span>
								<span>{stash.commitHash.substring(0, 7)}</span>
							</div>
						</div>
						<div class="stash-actions">
							<button class="ui-btn ui-btn-ghost pop-btn" onclick={() => popStash(stash.selector)}>Pop</button>
							<button class="ui-btn ui-btn-ghost drop-btn" onclick={() => dropStash(stash.selector)}>Drop</button>
						</div>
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

	.save-btn {
		padding: 4px 8px;
		font-size: 12px;
	}

	.save-btn:hover {
		background-color: var(--accent-hover);
		border-color: var(--accent-hover);
		color: var(--accent-text-hover);
	}

	.stash-row {
		display: flex;
		align-items: center;
		gap: 8px;
		padding: 4px 8px;
		transition: background-color 0.1s ease;
	}

	.stash-row:hover {
		background-color: var(--bg-hover);
	}

	.stash-info {
		flex: 1;
		min-width: 0;
	}

	.stash-message {
		font-size: 13px;
		font-weight: 500;
		white-space: nowrap;
		overflow: hidden;
		text-overflow: ellipsis;
	}

	.stash-meta {
		display: flex;
		align-items: center;
		gap: 6px;
		color: var(--text-muted);
		font-size: 12px;
	}

	.stash-branch::after {
		content: "•";
		margin-left: 6px;
	}

	.stash-actions {
		display: flex;
		gap: 8px;
		flex-shrink: 0;
	}

	.stash-actions :global(.ui-btn) {
		padding: 4px 8px;
		font-size: 12px;
	}

	.stash-row:hover .stash-actions :global(.ui-btn-ghost) {
		border-color: var(--bg-active);
	}

	.pop-btn:hover {
		border-color: var(--accent) !important;
		background-color: transparent;
		color: var(--accent);
	}

	.drop-btn:hover {
		border-color: var(--diff-remove-text) !important;
		background-color: transparent;
		color: var(--diff-remove-text);
	}
</style>