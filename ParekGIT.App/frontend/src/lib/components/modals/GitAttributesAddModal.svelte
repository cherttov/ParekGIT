<script>
	import Modal from "../Modal.svelte";
	import CustomScrollbar from "../CustomScrollbar.svelte";
	import { addBranchGitAttributes } from "../../ipc/commands";
	import { gitAttributes, gitAttributeEols } from "../../utils/templates";

	let { open = false, onclose } = $props();

	const blank = () => ({ gitAttributes: "", eol: "lf", customRules: "" });
	let form = $state(blank());
	let selectEl;
	let textareaEl = $state(null);

	const isValid = $derived(form.gitAttributes !== "" &&
		(!isCustomOnly || form.customRules.trim() !== "")
	);
	const isCustomOnly = $derived(form.gitAttributes === "custom");

	$effect(() => {
		if (!open) return;
		form = blank();
		if (textareaEl) textareaEl.style.height = "";
		const t = setTimeout(() => selectEl?.focus(), 100);
		return () => clearTimeout(t);
	});

	function confirm() {
		if (!isValid) return;
		addBranchGitAttributes({
			gitAttributes: form.gitAttributes,
			eol: form.eol,
			customRules: form.customRules.trim()
		});
		onclose?.();
	}

	function autoResize() {
		if (!textareaEl) return;
		if (textareaEl.scrollHeight > textareaEl.clientHeight) {
			const border = textareaEl.offsetHeight - textareaEl.clientHeight;
			textareaEl.style.height = `${textareaEl.scrollHeight + border}px`;
		}
	}
</script>

<Modal
	{open}
	title="Add .gitattributes"
	confirmText="Add .gitattributes"
	confirmDisabled={!isValid}
	onconfirm={confirm}
	{onclose}
>
	<div class="modal-row">
		<label for="gitattributes-add-template">Template</label>
		<select class="ui-input" id="gitattributes-add-template"
				bind:value={form.gitAttributes} bind:this={selectEl}
		>
			<option value="" disabled selected>Select template...</option>
			{#each gitAttributes as [value, label] (value)}
				<option {value}>{label}</option>
			{/each}
		</select>
	</div>
	
	<div class="modal-row">
		<label for="gitattributes-add-eol">Line endings</label>
		<select class="ui-input" id="gitattributes-add-eol"
				disabled={isCustomOnly} bind:value={form.eol}
		>
			{#each gitAttributeEols as [value, label] (value)}
				<option {value}>{label}</option>
			{/each}
		</select>
	</div>

	<div class="modal-row">
		<label for="gitattributes-add-custom">
			{isCustomOnly ? "Rules" : "Extra rules (optional)"}
		</label>
		<div class="scroll-wrapper textarea-wrapper">
			<textarea class="ui-input custom-rules scroll-textarea" id="gitattributes-add-custom"
					rows="4" placeholder={"*.bin binary\n*.sh text eol=lf"}
					bind:value={form.customRules} bind:this={textareaEl} oninput={autoResize}>
			</textarea>
			<CustomScrollbar container={textareaEl} value={form.customRules} />
		</div>
	</div>
</Modal>

<style>
	.custom-rules {
		resize: vertical;
		min-height: 72px;
		max-height: calc(100vh - 340px);
		overflow-y: auto;
	}
</style>