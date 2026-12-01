<script>
	import Modal from "../Modal.svelte";

	let { open = false, data = {}, onclose } = $props();
</script>

<Modal
	{open}
	title="Error"
	confirmText={null}
	cancelText="Close"
	{onclose}
>
	<div class="modal-row">
		<pre class="error-message">{data.message}</pre>
	</div>
</Modal>

<style>
	.error-message {
		white-space: pre-wrap;
		word-break: break-word;
		margin: 0;
		max-height: 256px;
		overflow-y: auto;
		font-family: inherit;
		font-size: 13px;
		user-select: text;
	}
</style>