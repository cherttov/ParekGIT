<script>
	import { view } from "../stores/view.svelte";
	import ChangeDiffViewer from "./ChangeDiffViewer.svelte";
	import DetailsDiffViewer from "./DetailsDiffViewer.svelte";

	let { el = $bindable() } = $props();
</script>

<div class="main-content" bind:this={el}>
	{#if view.tab === "changes"}
		<ChangeDiffViewer />
	{:else if view.tab === "history"}
		<DetailsDiffViewer />
	{/if}
</div>

<style>
	.main-content {
		min-width: 360px;
		flex: 1;
		overflow: hidden;
	}
</style>