<script>
	import CustomScrollbar from "./CustomScrollbar.svelte";
	import StatusBadge from "./StatusBadge.svelte";
	import { commitDetails } from "../stores/commitDetails.svelte";
	import { loadCommitFileDiff } from "../ipc/commands";
	import { parseDiff, isBinary } from "../utils/parseDiff";
	import { modal } from "../stores/modal.svelte";
	import { commit } from "../stores/commit.svelte";
	import { history } from "../stores/history.svelte";

	let wrapperEl = $state(null);
	let fileListEl = $state(null);
	let panelOpen = $state(false);

	const lines = $derived(commitDetails.diffText ? parseDiff(commitDetails.diffText) : null);
	const selectedFile = $derived(commitDetails.files.find((f) => f.path === commitDetails.selectedFile) ?? null);
	const fileCount = $derived(commitDetails.files.length);

	const headerMessage = $derived(commitDetails.loading ? "Loading details..." : (commitDetails.message || "Select a commit to view details"));
	const headerStats = $derived(commitDetails.loading || !commitDetails.hash ? "" : `${fileCount} file${fileCount === 1 ? "" : "s"} changed`);
	const footerText = $derived.by(() => {
		if (commitDetails.loading) return "Loading...";
		if (!commitDetails.hash) return "No commit selected";
		if (fileCount === 0) return "No files available";
		return null;
	});

	const message = $derived.by(() => {
		if (commitDetails.loading || !commitDetails.selectedFile) return "";
		if (commitDetails.loadingDiff) return "Loading diff...";
		if (isBinary(commitDetails.selectedFile)) return "Binary file changed (no preview available)";
		if (lines === null) return "(No changes or binary file)";
		if (lines === "binary") return "Binary file changed (no preview available)";
		if (lines === "empty") return "Empty file (no content to preview)";
		return "";
	});

	$effect(() => {
		if (!commitDetails.selectedFile && commitDetails.files && commitDetails.files.length > 0) {
			selectFile(commitDetails.files[0]);
		}
	});

	function selectFile(file) {
		panelOpen = false;
		if (commitDetails.selectedFile === file.path) return;
		commitDetails.selectedFile = file.path;
		commitDetails.diffText = "";

		if (isBinary(file.path)) {
			commitDetails.loadingDiff = true;
			return;
		}
		commitDetails.loadingDiff = true;
		loadCommitFileDiff(commitDetails.hash, file.path);
	}

	function viewCommitDetails() {
		const c = history.commits.find((x) => x.hash === commitDetails.hash);
		modal.open("commit-details", {
			...c,
			hash: commitDetails.hash,
			author: commitDetails.author,
			message: commitDetails.message
		});
	}

	function getLineContent(line) {
		const raw = line.type === "chunk" ? line.text : line.text.slice(2);
		return raw.endsWith("\r") ? raw.slice(0, -1) : raw;
	}
</script>

<svelte:window onclick={() => panelOpen = false} />

<div class="viewer">
	<div class="viewer-header">
		<div class="header-left">
			<button class="view-btn" title="View commit"
				disabled={commitDetails.loading || !commitDetails.hash} onclick={viewCommitDetails}>
				<div class="ui-icon icon-view"></div>
			</button>
			<span class="commit-message">{headerMessage}</span>
		</div>

		<div>
			<span class="commit-stats">{headerStats}</span>
		</div>
	</div>

	<div class="scroll-wrapper">
		<div class="scroll-container viewer-scroll" bind:this={wrapperEl}>
			<div class="diff-content">
				{#if message}
					<div class="diff-line diff-chunk">{message}</div>
				{:else if Array.isArray(lines) && commitDetails.selectedFile && !commitDetails.loading}
					{#each lines as line}
						{@const content = getLineContent(line)}
						<div class="diff-line" class:diff-add={line.type === "add"} class:diff-remove={line.type === "remove"} class:diff-chunk={line.type === "chunk"}>
							{#if content}
								{content}
							{:else}
								<br />
							{/if}
						</div>
					{/each}
				{/if}
			</div>
		</div>
		<CustomScrollbar container={wrapperEl} />
	</div>

	<div class="details-footer">
		<button class="footer-btn" disabled={commitDetails.loading || fileCount === 0}
			onclick={(e) => { e.stopPropagation(); panelOpen = !panelOpen; }}>
			 <span class="footer-value">
				{#if footerText}
					<span class="footer-text">{footerText}</span>
				{:else if selectedFile}
					<StatusBadge code={selectedFile.statusCode} />
					<span class="footer-path">{selectedFile.path}</span>
				{:else}
					<span class="footer-text">No files available</span>
				{/if}
			</span>
			<div class="ui-icon footer-arrow"></div>
		</button>

		<!-- svelte-ignore a11y_no_static_element_interactions -->
		<!-- svelte-ignore a11y_click_events_have_key_events -->
		<div class="dropdown-panel footer-panel" class:show={panelOpen} id="details-footer-panel" onclick={(e) => e.stopPropagation()}>
			<div class="scroll-wrapper">
				<div class="scroll-container" bind:this={fileListEl}>
					{#each commitDetails.files as file (file.path)}
						<!-- svelte-ignore a11y_click_events_have_key_events -->
						<div class="dropdown-item" class:active={commitDetails.selectedFile === file.path} onclick={() => selectFile(file)}>
							<StatusBadge code={file.statusCode} />
							<span>{file.path}</span>
						</div>
					{/each}
				</div>
				<CustomScrollbar container={fileListEl} />
			</div>
		</div>
	</div>
</div>
<!-- svelte-ignore a11y_click_events_have_key_events -->
<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="dropdown-backdrop" class:show={panelOpen} onclick={() => panelOpen = false}></div>

<style>
	.viewer {
		display: flex;
		flex-direction: column;
		height: 100%;
		background-color: var(--bg-main);
	}

	.viewer-header {
		display: flex;
		align-items: center;
		justify-content: space-between;
		gap: 16px;
		padding: 8px;
		background-color: var(--bg-panel);
		font-size: 13px;
		font-weight: 500;
		flex-shrink: 0;
		overflow: hidden;
	}

	.header-left {
		display: flex;
		align-items: center;
		overflow: hidden;
		gap: 8px;
		flex: 1;
		min-width: 0;
	}

	.view-btn {
		display: flex;
		align-items: center;
		justify-content: center;
		padding: 0;
		background: transparent;
		border: none;
		color: var(--text-muted);
		transition: color 0.1s ease;
	}

	.view-btn:hover {
		color: var(--accent);
	}

	.view-btn:disabled {
		opacity: 0.4;
		pointer-events: none;
	}

	.icon-view {
		width: 16px;
		height: 16px;
		mask-image: url("assets/icons/materials_open_in_new.svg");
	}

	.commit-message {
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
	}

	.commit-stats {
		color: var(--text-muted);
		font-size: 12px;
		white-space: nowrap;
		flex-shrink: 0;
	}

	.viewer-scroll {
		overflow-x: hidden;
	}

	.diff-content {
		width: 100%;
		min-width: 0;
		white-space: normal;
	}

	.diff-line {
		position: relative;
		padding: 0 8px 0 calc(4px + 2ch);
		white-space: break-spaces;
		overflow-wrap: anywhere;
	}

	.diff-line.diff-chunk {
		padding-left: 4px;
	}

	.diff-line.diff-add::before,
	.diff-line.diff-remove::before {
		position: absolute;
		left: 4px;
		top: 0;
		user-select: none;
		pointer-events: none;
	}

	.diff-line.diff-add::before {
		content: "+";
	}

	.diff-line.diff-remove::before {
		content: "-";
	}

	.details-footer {
		position: relative;
		height: 32px;
		flex-shrink: 0;
		background-color: var(--bg-panel);
		z-index: 100;
	}

	.details-footer:has(.footer-panel.show) {
		z-index: 1000;
	}

	.footer-btn {
		width: 100%;
		height: 100%;
		padding: 0 6px 0 8px;
		background: transparent;
		border: none;
		color: var(--text-primary);
		font-family: inherit;
		font-weight: 500;
		display: flex;
		align-items: center;
		justify-content: space-between;
		transition: background-color 0.1s ease;
	}

	.footer-btn:hover {
		background-color: var(--bg-hover);
	}

	.footer-btn:disabled {
		opacity: 0.4;
		pointer-events: none;
	}

	.footer-value {
		display: flex;
		align-items: center;
		gap: 8px;
		flex: 1;
		min-width: 0;
		overflow: hidden;
	}

	.footer-path {
		min-width: 0;
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
		direction: rtl;
		text-align: left;
		font-size: 13px;
	}

	.footer-text {
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
	}

	.footer-arrow {
		width: 20px;
		height: 20px;
		color: var(--text-primary);
		mask-image: url("assets/icons/materials_arrow_drop_down.svg");
		transform: rotate(-180deg);
		transition: transform 0.2s ease;
	}

	.details-footer:has(.footer-panel.show) .footer-arrow {
		transform: rotate(0deg);
	}

	.footer-panel {
		display: flex;
		visibility: hidden;
		top: auto;
		bottom: 100%;
		max-height: 240px;
		opacity: 0;
		border-bottom: 1px solid transparent;
		transition: opacity 0.2s ease, visibility 0.2s;
	}

	.footer-panel.show {
		visibility: visible;
		opacity: 1;
		border-bottom-color: var(--border-color);
	}
</style>