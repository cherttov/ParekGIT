<script>
	import Modal from "../Modal.svelte";
	import { branch } from "../../stores/branch.svelte";
	import { changes } from "../../stores/changes.svelte";
	import { checkoutBranch } from "../../ipc/commands";

	let { open = false, data = {}, onclose } = $props();

	const targetBranch = $derived(data.branch);
	const count = $derived(changes.files.length);

	function confirm() {
		if (!targetBranch) return;
		checkoutBranch(targetBranch, true);
		onclose?.();
	}

	function takeChanges() {
		if (!targetBranch) return;
		checkoutBranch(targetBranch);
	}
</script>

<Modal 
	{open}
	title="Switch branch"
	confirmText="Stash changes"
	cancelText="Bring changes"
	onconfirm={confirm}
	oncancel={takeChanges}
	{onclose}
>
	<div class="modal-row">
		<p class="modal-text">
			You have
			<span class="highlight-name inline">{count} changed file{count === 1 ? "" : "s"}</span>
			on
			<span class="highlight-name inline">{branch.name}</span>
		</p>
	</div>

	<div class="modal-row">
		<p class="modal-text">
			What would you like to do before switching to
			<span class="highlight-name inline">{targetBranch?.name ?? ""}</span>?
		</p>
	</div>
</Modal>