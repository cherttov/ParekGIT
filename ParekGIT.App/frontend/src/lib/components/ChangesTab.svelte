<script>
	import CustomScrollbar from "./CustomScrollbar.svelte";
	import StatusBadge from "./StatusBadge.svelte";
	import { changes } from "../stores/changes.svelte";
	import { branch } from "../stores/branch.svelte";
	import { commit } from "../stores/commit.svelte";
	import { contextMenu } from "../stores/contextMenu.svelte";
	import { changeMenuItems, changesMasterMenuItems } from "./menus/changesContextMenu";
	import { commitChanges, loadChangeDiff } from "../ipc/commands";
	import { changeDiff } from "../stores/changeDiff.svelte";

	let { active = false } = $props();
	let listEl = $state(null);
	let descEl = $state(null);
	const count = $derived(changes.files.length);

	const checkedCount = $derived(changes.checkedPaths.length);
	const canCommit = $derived(branch.name !== "" && commit.message.trim() !== "" && checkedCount > 0 && !commit.committing);

	function onSelect(f) {
		changes.select(f.path);
		changeDiff.filePath = f.path;
		changeDiff.loading = true;
		changeDiff.diffText = "";
		loadChangeDiff(f.path);
	}
</script>

<div class="changes-tab" class:active>
	<!-- svelte-ignore a11y_no_static_element_interactions -->
	<div class="changes-header" oncontextmenu={(e) => contextMenu.open(e, changesMasterMenuItems())}>
		<span>{count} changed file{count === 1 ? "" : "s"}</span>
		<input type="checkbox" class="ui-checkbox" disabled={count === 0} checked={changes.allChecked}
			onchange={(e) => changes.setAllChecked(e.currentTarget.checked)} />
	</div>

	<div class="scroll-wrapper">
		<div class="scroll-container" bind:this={listEl}>
			{#each changes.files as file (file.path)}
				<!-- svelte-ignore a11y_no_static_element_interactions -->
				<!-- svelte-ignore a11y_click_events_have_key_events -->
				<div class="change-item" class:selected={changes.selectedPath === file.path} onclick={() => onSelect(file)}
					oncontextmenu={(e) => contextMenu.open(e, changeMenuItems(file), file.path)}>
					<div class="change-item-left">
						<StatusBadge code={file.statusCode} />
						<div class="change-path">{file.path}</div>
					</div>
					<input type="checkbox" class="ui-checkbox"
						bind:checked={file.checked} onclick={(e) => e.stopPropagation()} />
				</div>
			{/each}
		</div>
		<CustomScrollbar container={listEl} />
	</div>

	<div class="commit-form">
		<input type="text" class="ui-input message-input" placeholder="Message (required)" bind:value={commit.message} />
		<div class="scroll-wrapper textarea-wrapper">
			<textarea class="ui-input description-input scroll-textarea" placeholder="Description"
					bind:value={commit.description} bind:this={descEl}></textarea>
			<CustomScrollbar container={descEl} value={commit.description} />
		</div>
		
		<button class="ui-btn ui-btn-primary commit-btn" disabled={!canCommit} onclick={commitChanges}>
			{#if !branch.name}
				Loading...
			{:else if checkedCount > 0}
				Commit {checkedCount} file{checkedCount === 1 ? "" : "s"} to <strong>{branch.name}</strong>
			{:else}
				Commit
			{/if}
		</button>
	</div>
</div>

<style>
	.changes-tab {
		display: none;
		flex-direction: column;
		flex: 1;
		overflow: hidden;
		min-height: 0;
	}

	.changes-tab.active {
		display: flex;
	}

	.changes-header {
		display: flex;
		align-items: center;
		justify-content: space-between;
		font-size: 13px;
		padding: 4px 8px;
		background-color: var(--bg-hover);
		flex-shrink: 0;
	}

	.change-item {
		display: flex;
		align-items: center;
		justify-content: space-between;
		gap: 8px;
		padding: 4px 8px;
		border-left: 2px solid transparent;
		transition: background-color 0.1s ease, border-color 0.1s ease;
	}

	.change-item:hover,
	.change-item.selected {
		background-color: var(--bg-hover);
	}

	.change-item.selected {
		border-left-color: var(--accent);
	}

	.change-item-left {
		display: flex;
		align-items: center;
		gap: 8px;
		overflow: hidden;
		flex: 1;
	}

	.change-path {
		font-size: 13px;
		white-space: nowrap;
		overflow: hidden;
		text-overflow: ellipsis;
	}

	.commit-form {
		padding: 8px;
		display: flex;
		flex-direction: column;
		gap: 8px;
		background-color: var(--bg-hover);
	}

	.commit-form .ui-input {
		background-color: var(--bg-panel);
	}

	.commit-btn {
		display: block;
		width: 100%;
		padding: 4px;
		border: none;
		white-space: normal;
	}

	.message-input {
		height: 26px;
	}

	.description-input {
		min-height: 58px;
		height: 138px;
		resize: vertical;
		max-height: calc(40vh + 10px);
	}
</style>