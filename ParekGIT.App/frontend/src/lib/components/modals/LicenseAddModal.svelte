<script>
	import Modal from "../Modal.svelte";
    import { config } from "../../stores/config.svelte";
    import { repo } from "../../stores/repo.svelte";
	import { addBranchLicense, loadLocalConfig } from "../../ipc/commands";
	import { licenses } from "../../utils/templates";

	let { open = false, onclose } = $props();
    const blank = () => ({ license: "", year: "", organization: "", project: "" });
	let form = $state(blank());
	let selectEl;

	const isValid = $derived(form.license !== "");
    const defaultAuthor = $derived(config.localName || config.globalName || "");

	$effect(() => {
		if (!open) return;
		form = blank();
        loadLocalConfig();
		const t = setTimeout(() => selectEl?.focus(), 100);
		return () => clearTimeout(t);
	});

	function confirm() {
		if (!isValid) return;
		addBranchLicense({
            license: form.license,
            year: form.year.trim(),
            organization: form.organization.trim(),
            project: form.project.trim()
        });
		onclose?.();
	}

	function handleKeydown(e) {
		if (e.key === "Enter" && !e.isComposing) confirm();
	}
</script>

<Modal
	{open}
	title="Add LICENSE"
	confirmText="Add LICENSE"
	confirmDisabled={!isValid}
	onconfirm={confirm}
	{onclose}
>
	<div class="modal-row">
		<label for="license-add-template">License</label>
		<select class="ui-input" id="license-add-template"
				bind:value={form.license} bind:this={selectEl}
		>
			<option value="" disabled selected>Select license...</option>
			{#each licenses as [value, label] (value)}
				<option {value}>{label}</option>
			{/each}
		</select>
	</div>

    <div class="modal-row">
        <label for="license-add-year">Year</label>
        <input id="license-add-year" type="text"
            class="ui-input" placeholder={String(new Date().getFullYear())}
            bind:value={form.year} onkeydown={handleKeydown}/>
    </div>

    <div class="modal-row">
        <label for="license-add-organization">Organization</label>
        <input id="license-add-organization" type="text"
            class="ui-input" placeholder={defaultAuthor}
            bind:value={form.organization} onkeydown={handleKeydown}/>
    </div>

    <div class="modal-row">
        <label for="license-add-project">Project</label>
        <input id="license-add-project" type="text"
            class="ui-input" placeholder={repo.name}
            bind:value={form.project} onkeydown={handleKeydown}/>
    </div>
</Modal>