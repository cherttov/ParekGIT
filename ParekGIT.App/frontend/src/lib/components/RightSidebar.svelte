<script>
	import ChangesTab from "./ChangesTab.svelte";
	import HistoryTab from "./HistoryTab.svelte";
	import { layout } from "../stores/layout.svelte";
	import { view } from "../stores/view.svelte";

	let { el = $bindable() } = $props();
</script>

<div class="right-sidebar" bind:this={el} style:width="{layout.rightSidebarWidth}px">
	<div class="tab-selector">
		<button class="tab-btn" class:active={view.tab === "changes"} onclick={() => view.tab = "changes"}>
			Changes
		</button>
		<button class="tab-btn" class:active={view.tab === "history"} onclick={() => view.tab = "history"}>
			History
		</button>
	</div>

	<ChangesTab active={view.tab === "changes"} />
	<HistoryTab active={view.tab === "history"} />
</div>

<style>
	.right-sidebar {
		width: 256px;
		min-width: 192px;
		background-color: var(--bg-panel);
		display: flex;
		flex-direction: column;
		height: 100%;
		overflow: hidden;
		flex-shrink: 0;
	}

	.tab-selector {
		display: flex;
		background-color: var(--bg-panel);
		flex-shrink: 0;
	}

	.tab-btn {
		flex: 1;
		background: transparent;
		border: none;
		color: var(--text-muted);
		font-family: inherit;
		font-size: 13px;
		font-weight: 500;
		padding: 8px 0;
		transition: color 0.1s ease, background-color 0.1s ease;
	}

	.tab-btn:hover {
		color: var(--text-primary);
		background-color: var(--bg-hover);
	}

	.tab-btn.active {
		color: var(--text-primary);
	}
</style>