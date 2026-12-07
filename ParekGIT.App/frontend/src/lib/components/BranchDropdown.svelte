<script>
	import { branches } from "../stores/branches.svelte";
	import { branch } from "../stores/branch.svelte";
	import { repo } from "../stores/repo.svelte";
	import { checkoutBranch } from "../ipc/commands";
	import { modal } from "../stores/modal.svelte";
	import { contextMenu } from "../stores/contextMenu.svelte";
	import { branchMenuItems } from "./menus/branchContextMenu";
	import { changes } from "../stores/changes.svelte";
	import CustomScrollbar from "./CustomScrollbar.svelte";

	let { show = false, onclose } = $props();
	let searchTerm = $state("");
	let listEl = $state(null);

	$effect(() => { if (show) searchTerm = ""; });

	const filtered = $derived(
		branches.list.filter(b => b.name.toLowerCase().includes(searchTerm.toLowerCase()))
	);

	function selectBranch(b) {
		onclose?.();

		if (!repo.path || b.isDetached || branch.name === b.name) return;

		if (changes.files.length > 0) {
			modal.open("branch-checkout-warning", { branch: b});
			return;
		}

		checkoutBranch(b);
	}

	function newBranch() {
		onclose?.();
		modal.open("branch-new");
	}
</script>

<div class="dropdown-panel" class:show>
	<div class="dropdown-filter">
		<div class="ui-icon dropdown-filter-icon"></div>
		<input type="text" bind:value={searchTerm} class="ui-input" placeholder="Search" />
		<button class="ui-btn ui-btn-primary" onclick={newBranch}>New</button>
	</div>

	<div class="scroll-wrapper">
		<div class="scroll-container" bind:this={listEl}>
			{#each filtered as b (b.name)}
				<!-- svelte-ignore a11y_no_static_element_interactions -->
				<!-- svelte-ignore a11y_click_events_have_key_events -->
				<div
					class="dropdown-item" class:active={branch.name === b.name}
					onclick={() => selectBranch(b)}
					oncontextmenu={(e) => contextMenu.open(e, branchMenuItems(b), `branch:${b.name}`)}
				>
					<span class="dropdown-item-text">{b.name}</span>
					{#if repo.hasRemote && !b.isRemote && !b.isDetached && !b.remoteBranch}
						<span class="ui-icon unpublished-icon"></span>
					{/if}
				</div>
			{/each}
		</div>
		<CustomScrollbar container={listEl} />
	</div>
</div>

<style>
	.unpublished-icon {
		width: 14px;
		height: 14px;
		color: var(--text-muted);
		mask-image: url("assets/icons/materials_publish.svg");
	}
</style>