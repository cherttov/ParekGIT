<script>
	import Modal from "../Modal.svelte";

	let { open = false, data = {}, onclose } = $props();
</script>


<Modal
	{open}
	title="Commit details"
	confirmText={null}
	{onclose}
>
</Modal>