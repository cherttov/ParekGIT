<script>
	import Modal from "../Modal.svelte";
	import { addBranchGitIgnore } from "../../ipc/commands";
	import { gitIgnores } from "../../utils/templates";

	let { open = false, onclose } = $props();
	let template = $state("");
	let selectEl;

	const isValid = $derived(template !== "");

	$effect(() => {
		if (!open) return;
		template = "";
		const t = setTimeout(() => selectEl?.focus(), 100);
		return () => clearTimeout(t);
	});

	function confirm() {
		if (!isValid) return;
		addBranchGitIgnore(template);
		onclose?.();
	}

	function handleKeydown(e) {
		if (e.key === "Enter" && !e.isComposing) confirm();
	}
</script>

<Modal
	{open}
	title="Add .gitignore"
	confirmText="Add .gitignore"
	confirmDisabled={!isValid}
	onconfirm={confirm}
	{onclose}
>
	<div class="modal-row">
		<label for="gitignore-add-template">Template</label>
		<select class="ui-input" id="gitignore-add-template"
				bind:value={template} bind:this={selectEl}
				onkeydown={handleKeydown}
		>
			<option value="" disabled selected>Select template...</option>
			{#each gitIgnores as [value, label] (value)}
				<option {value}>{label}</option>
			{/each}
		</select>
	</div>
</Modal>