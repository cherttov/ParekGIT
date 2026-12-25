<script>
	import CustomScrollbar from "./CustomScrollbar.svelte";
	import { history } from "../stores/history.svelte";
	import { contextMenu } from "../stores/contextMenu.svelte";
	import { historyMenuItems } from "./menus/historyContextMenu";
	import { loadMoreBranchHistory, loadCommitDetails } from "../ipc/commands";
	import { commitDetails } from "../stores/commitDetails.svelte";

	let { active = false } = $props();
	let listEl = $state(null);

	const NEAR_BOTTOM_PX = 30;
	
	function onScroll() {
		if (!listEl) return;
		const nearBottom = listEl.scrollTop + listEl.clientHeight >= listEl.scrollHeight - NEAR_BOTTOM_PX;
		if (nearBottom) loadMoreBranchHistory();
	}

	function onSelect(c) {
		if (history.selectedHash === c.hash) return;
		history.select(c.hash);
		commitDetails.startLoad(c.hash);
		loadCommitDetails(c.hash);
	}
</script>

<div class="history-tab" class:active>
	<div class="scroll-wrapper">
		<div class="scroll-container" bind:this={listEl} onscroll={onScroll}>
			{#each history.commits as c, i (c.hash)}
				<!-- svelte-ignore a11y_click_events_have_key_events -->
				<!-- svelte-ignore a11y_no_static_element_interactions -->
				<div class="history-item" class:selected={history.selectedHash === c.hash}
					onclick={() => onSelect(c)} oncontextmenu={(e) => contextMenu.open(e, historyMenuItems(c, i === 0), c.hash)}>
						<div class="history-message">{c.message}</div>
						<div class="history-meta">
							<div class="history-author">{c.author.name}</div>
							<div>{c.timeAgo}</div>
						</div>
				</div>
			{/each}
		</div>
		<CustomScrollbar container={listEl} />
	</div>
</div>

<style>
	.history-tab {
		display: none;
		flex-direction: column;
		flex: 1;
		overflow: hidden;
		min-height: 0;
	}

	.history-tab.active {
		display: flex;
	}

	.history-item {
		display: flex;
		flex-direction: column;
		gap: 4px;
		padding: 4px 8px;
		border-left: 2px solid transparent;
		transition: background-color 0.1s ease, border-color 0.1s ease;
	}

	.history-item:hover,
	.history-item.selected {
		background-color: var(--bg-hover);
	}

	.history-item.selected {
		border-left-color: var(--accent);
	}

	.history-message {
		font-size: 13px;
		font-weight: 500;
		white-space: nowrap;
		overflow: hidden;
		text-overflow: ellipsis;
	}

	.history-meta {
		display: flex;
		align-items: center;
		gap: 6px;
		color: var(--text-muted);
		font-size: 12px;
	}

	.history-author::after {
		content: "•";
		margin-left: 6px;
	}
</style>