<script>
	import { repo } from "../stores/repo.svelte";
	import { modal } from "../stores/modal.svelte";
	import { IpcActions } from "../ipc/actions";
	import { repositories } from "../stores/repositories.svelte";
	import { openRepo } from "../ipc/commands";
	import { contextMenu } from "../stores/contextMenu.svelte";
	import { repoMenuItems } from "./menus/repoContextMenu";
	import { addRepoItems } from "./menus/repoContextMenu";
	import CustomScrollbar from "./CustomScrollbar.svelte";

	let { show = false, onclose } = $props();
	let searchTerm = $state("");
	let listEl = $state(null);

	$effect(() => { if (show) searchTerm = ""; });

	const filtered = $derived(
		repositories.list.filter(r => r.name.toLowerCase().includes(searchTerm.toLowerCase()))
	);

	function selectRepo(r) {
		if (!r.isValid) {
			modal.open("repo-missing", { repoPath: r.absolutePath });
			onclose?.();
			return;
		}
		openRepo(r);
		onclose?.();
	}
</script>

<div class="dropdown-panel" class:show>
	<div class="dropdown-filter">
		<div class="ui-icon dropdown-filter-icon"></div>
		<input class="ui-input" type="text" bind:value={searchTerm} placeholder="Search" />

		<button class="ui-btn ui-btn-primary" onclick={(e) => contextMenu.open(e, addRepoItems)}>
			Add
			<div class="ui-icon filter-arrow"></div>
		</button>
	</div>

	<div class="scroll-wrapper">
		<div class="scroll-container" bind:this={listEl}>
			{#each filtered as r}
				<!-- svelte-ignore a11y_no_static_element_interactions -->
				<!-- svelte-ignore a11y_click_events_have_key_events -->
				<div
					class="dropdown-item"
					class:active={repo.path === r.absolutePath}
					class:invalid={!r.isValid}
					class:remote={!!r.remoteUrl}
					title={!r.isValid ? "Repository folder not found" : ""}
					onclick={() => selectRepo(r)}
					oncontextmenu={(e) => contextMenu.open(e, repoMenuItems(r))}
				>
					<span class="dropdown-item-text">{r.name}</span>
				</div>
			{/each}
		</div>
		<CustomScrollbar container={listEl} />
	</div>
</div>

<style>
	.filter-arrow {
		width: 18px;
		height: 18px;
		margin-right: -4px;
		mask-image: url("assets/icons/materials_arrow_drop_down.svg");
	}

	.dropdown-item.invalid {
		opacity: 0.5;
		font-style: italic;
	}

	.dropdown-item.invalid::after {
		content: "invalid";
		margin-left: 6px;
	}

	.dropdown-item.remote::after {
		content: "(remote)";
		font-style: italic;
		opacity: 0.5;
		margin-left: 6px;
	}

	.dropdown-item.invalid.remote::after {
		content: "invalid, remote";
		margin-left: 6px;
	}
</style>