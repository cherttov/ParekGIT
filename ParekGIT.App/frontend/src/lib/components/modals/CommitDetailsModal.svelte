<script>
	import Modal from "../Modal.svelte";

	let { open = false, data = {}, onclose } = $props();

	const hash = $derived(data?.hash ?? "");
	const authorName = $derived(data?.author?.name ?? "");
	const authorEmail = $derived(data?.author?.email ?? "");
	const author = $derived(
		authorEmail ? (authorName ? `${authorName} <${authorEmail}>` : `<${authorEmail}>`) : authorName
	);
	const message = $derived(data?.message ?? "");
	const description = $derived(data?.description ?? "");
	const date = $derived(formatDate(data?.commitDate, data?.timeAgo));

	function formatDate(rawDate, timeAgo) {
		if (!rawDate) return timeAgo ?? "";
		const d = new Date(rawDate);
		if (Number.isNaN(d.getTime())) return timeAgo ?? "";
		const pad = (n) => String(n).padStart(2, "0");
		const formatted = `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
		return timeAgo ? `${formatted} (${timeAgo})` : formatted;
	}
</script>


<Modal
	{open}
	title="Commit details"
	confirmText= {null}
	cancelText="Close"
	{onclose}
>
	<div class="modal-row">
		<p class="modal-text">Hash</p>
		<p class="modal-text details-value">{hash}</p>
	</div>

	<div class="modal-row">
		<p class="modal-text">Author</p>
		<p class="modal-text details-value">{author}</p>
	</div>

	<div class="modal-row">
		<p class="modal-text">Message</p>
		<p class="modal-text details-value">{message}</p>
	</div>

	{#if description}
		<div class="modal-row">
			<p class="modal-text">Description</p>
			<p class="modal-text details-value details-description">{description}</p>
		</div>
	{/if}

	<div class="modal-row">
		<p class="modal-text">Date</p>
		<p class="modal-text details-value">{date}</p>
	</div>
</Modal>

<style>
	.details-value {
		font-size: 13px;
		color: var(--text-secondary);
		word-break: break-word;
		user-select: text;
	}

	.details-description {
		white-space: pre-wrap;
	}
</style>