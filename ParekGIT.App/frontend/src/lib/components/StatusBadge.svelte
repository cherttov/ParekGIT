<script>
	let { code, untracked = "?" } = $props();

	const status = $derived(
		code.includes(untracked) ? { letter: "U", name: "untracked", title: "Untracked" } :
		code.includes("A") ? { letter: "A", name: "added", title: "Added" } :
		code.includes("D") ? { letter: "D", name: "deleted", title: "Deleted" } :
		code.includes("R") ? { letter: "R", name: "renamed", title: "Renamed" } :
		{ letter: "M", name: "modified", title: "Modified" }
	);
</script>

<span class="status-badge {status.name}" title={status.title}>{status.letter}</span>

<style>
	.status-badge {
		font-size: 15px;
		font-weight: 500;
		width: 16px;
		text-align: center;
		flex-shrink: 0;
	}

	.untracked { color: var(--status-untracked); }
	.added     { color: var(--status-added); }
	.modified  { color: var(--status-modified); }
	.deleted   { color: var(--status-deleted); }
	.renamed   { color: var(--status-renamed); }
</style>