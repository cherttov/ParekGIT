<script>
	import Modal from "../Modal.svelte";
	import { branches } from "../../stores/branches.svelte";
	import { branch } from "../../stores/branch.svelte";
	import { mergeBranch } from "../../ipc/commands";

	let { open = false, data = {}, onclose } = $props();
	let source = $state("");
	let target = $state("");

	let validBranches = $derived(branches.list.filter((b) => !b.isDetached));
	const isValid = $derived(source !== "" && target !== "" && source !== target);

	$effect(() => {
		if (!open) return;
		source = "";
		target = data.targetBranch ?? branch.name;
	});

	function confirm() {
		if (!isValid) return;
		mergeBranch(source, target);
		onclose?.();
	}
</script>

<Modal
	{open}
	title="Merge branches"
	confirmText="Merge branches"
	confirmDisabled={!isValid}
	onconfirm={confirm}
	{onclose}
>
	<div class="modal-row">
		<p class="modal-text">
			Are you sure you want to merge
			<span class="highlight-name inline">{source || "{ none }"}</span>
			into 
			<span class="highlight-name inline">{target}</span>
		</p>
	</div>

	<div class="modal-row">
		<div class="merge-selector">
			<select class="ui-input" bind:value={source}>
				<option value="" disabled selected>Select source...</option>
				{#each validBranches as b (b.name)}
					<option value={b.name}>{b.name}</option>
				{/each}
			</select>
			<div class="ui-icon merge-arrow"></div>
			<select class="ui-input" bind:value={target}>
				{#each validBranches as b (b.name)}
					<option value={b.name}>{b.name}</option>
				{/each}
			</select>
		</div>
	</div>
</Modal>

<style>
	.merge-selector {
		display: flex;
		align-items: center;
		gap: 12px;
		margin-top: 8px;
		width: 100%;
	}

	.merge-selector :global(.ui-input) {
		flex: 1;
		min-width: 0;
	}

	.merge-arrow {
		width: 24px;
		height: 24px;
		color: var(--text-muted);
		mask-image: url("assets/icons/materials_arrow_drop_down.svg");
		transform: rotate(-90deg);
	}
</style>