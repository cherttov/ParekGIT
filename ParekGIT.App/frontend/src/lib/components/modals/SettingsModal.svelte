<script>
	import { untrack } from "svelte";
	import Modal from "../Modal.svelte";
	import { app } from "../../stores/app.svelte";
	import { loadThemes, saveSettings, showInExplorer, clearLogs } from "../../ipc/commands";

	let { open = false, onclose } = $props();
	let theme = $state("");

	$effect(() => {
		if (!open) return;
		loadThemes();
		theme = untrack(() => app.theme);
	});

	function confirm() {
		app.theme = theme;
		saveSettings(theme);
		onclose?.();
	}
</script>


<Modal
	{open}
	title="Settings"
	confirmText="Save"
	onconfirm={confirm}
	{onclose}
>
	<div class="modal-row">
		<label for="settings-theme-select">Theme</label>
		<div class="modal-field-row">
			<select class="ui-input" id="settings-theme-select" bind:value={theme}>
				{#each app.themes as t (t.id)}
					<option value={t.id}>{t.name}</option>
				{/each}
			</select>
			<button class="ui-btn ui-btn-ghost" onclick={() => showInExplorer("%THEMES%")}>Browse</button>
		</div>
		
	</div>

	<div class="modal-row">
		<p class="modal-text">Logs</p>
		<div class="modal-btn-row">
			<button class="ui-btn ui-btn-ghost " onclick={() => showInExplorer("%APP_DATA%")}>
				View logs
			</button>
			<button class="ui-btn ui-btn-ghost " onclick={clearLogs}>
				Clear logs
			</button>
		</div>
	</div>
</Modal>