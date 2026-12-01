<script>
	import { contextMenu } from "../stores/contextMenu.svelte";

	let el = $state(null);
	let w = $state(0), h = $state(0);
	let vw = $state(0), vh = $state(0);

	const place = (pos, size, max) => (pos + size > max ? Math.max(0, pos - size) : pos);

	function run(item) {
		contextMenu.close();
		item.onclick?.();
	}
</script>

<svelte:window 
	bind:innerWidth={vw} 
	bind:innerHeight={vh}
	onpointerdown={(e) => { if (contextMenu.visible && e.button === 0 && !el?.contains(e.target)) contextMenu.close() }}
	onkeydown={(e) => { if (contextMenu.visible && e.key === "Escape") { e.preventDefault(); contextMenu.close(); }}}
	onresize={() => contextMenu.close() }
	oncontextmenu={(e) => e.preventDefault()}
/>

<div class="context-menu" class:show={contextMenu.visible} bind:this={el} bind:offsetWidth={w} bind:offsetHeight={h}
	style:left="{place(contextMenu.x, w, vw)}px" style:top="{place(contextMenu.y, h, vh)}px">
	{#each contextMenu.items as item}
		{#if item === "divider"}
			<div class="context-menu-divider"></div>
		{:else}
			<button class="context-menu-item" disabled={item.disabled} onclick={() => run(item)}>
				{item.label}
			</button>
		{/if}
	{/each}
</div>

<style>
	.context-menu {
		display: flex;
		flex-direction: column;
		position: fixed;
		visibility: hidden;
		opacity: 0;
		pointer-events: none;
		z-index: 3000;
		background-color: var(--bg-deep);
		border: 1px solid var(--border-color);
		padding: 4px 0;
		min-width: 164px;
		border-radius: 6px;
	}

	.context-menu.show {
		visibility: visible;
		opacity: 1;
		pointer-events: auto;
		transition: opacity 0.1s ease, visibility 0.1s;
	}

	.context-menu-item {
		background: transparent;
		border: none;
		width: 100%;
		text-align: left;
		font-family: inherit;
		font-size: 13px;
		color: var(--text-primary);
		padding: 6px 16px;
		transition: background-color 0.1s ease;
	}

	.context-menu-item:hover {
		background-color: var(--bg-hover);
	}

	.context-menu-item:disabled {
		opacity: 0.4;
		pointer-events: none;
	}

	.context-menu-divider {
		height: 1px;
		background-color: var(--border-color);
		margin: 4px 0;
		flex-shrink: 0;
		pointer-events: none;
	}
</style>