<script>
	import { branch } from "../stores/branch.svelte.js";
	import { repo } from "../stores/repo.svelte.js";
	import { layout } from "../stores/layout.svelte.js";
	import RepoDropdown from "./RepoDropdown.svelte";
	import BranchDropdown from "./BranchDropdown.svelte";
	import { contextMenu } from "../stores/contextMenu.svelte.js";
	import { topbarRepoMenuItems } from "./menus/repoContextMenu.js";
	import { topbarBranchMenuItems } from "./menus/branchContextMenu.js";
	import { modal } from "../stores/modal.svelte.js";

	let repoOpen = $state(false);
	let branchOpen = $state(false);

	$effect(() => {
		if (modal.active) { 
			repoOpen = false;
			branchOpen = false;
		}
	});

	function toggleRepo(e) {
		e.stopPropagation();
		repoOpen = !repoOpen;
		if (repoOpen) branchOpen = false;
	}

	function toggleBranch(e) {
		e.stopPropagation();
		branchOpen = !branchOpen;
		if (branchOpen) repoOpen = false;
	}

	function closeAll() {
		repoOpen = false;
		branchOpen = false;
	}
</script>

<div class="topbar">
	<div class="topbar-logo">P.GIT</div>

	<div class="dropdown-slot repos">
		<button class="topbar-btn" onclick={toggleRepo} oncontextmenu={(e) => contextMenu.open(e, topbarRepoMenuItems(repo))}>
			<div class="btn-text-group">
				<span class="btn-label">
					Current repository:
				</span>
				<span class="btn-value">{repo.name || "None"}</span>
			</div>
			<div class="ui-icon btn-arrow"></div>
		</button>
		<RepoDropdown show={repoOpen} onclose={closeAll} />
	</div>

	<div class="dropdown-slot branches" style:width="{layout.rightSidebarWidth}px">
		<button class="topbar-btn" onclick={toggleBranch} disabled={!repo.path} oncontextmenu={(e) => contextMenu.open(e, topbarBranchMenuItems(branch))}>
			<div class="btn-text-group">
				<span class="btn-label">
					Current branch:
				</span>
				<span class="btn-value">{branch.name || "None"}</span>
			</div>
			<div class="ui-icon btn-arrow"></div>
		</button>
		<BranchDropdown show={branchOpen} onclose={closeAll} />
	</div>
</div>
<!-- svelte-ignore a11y_click_events_have_key_events -->
<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="dropdown-backdrop" class:show={repoOpen || branchOpen} onclick={closeAll}></div>

<style>
	.topbar {
		width: 100%;
		height: 32px;
		background-color: var(--bg-deep);
		display: flex;
		z-index: 1000;
		overflow: visible;
	}

	.topbar-logo {
		width: 48px;
		flex-shrink: 0;
		font-size: 13px;
		font-weight: bold;
		display: flex;
		align-items: center;
		justify-content: center;
	}

	.dropdown-slot {
		position: relative;
		height: 100%;
	}

	.dropdown-slot.repos {
		flex: 1;
		min-width: 0;
	}

	.dropdown-slot.branches {
		width: 256px;
		min-width: 192px;
		flex-shrink: 0;
	}

	.topbar-btn {
		width: 100%;
		height: 100%;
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

	.topbar-btn:hover {
		background-color: var(--accent);
	}

	.topbar-btn:disabled {
		opacity: 0.4;
		pointer-events: none;
	}

	.btn-text-group {
		display: flex;
		align-items: center;
		gap: 6px;
		overflow: hidden;
		flex: 1;
	}

	.btn-label {
		color: var(--text-label);
		white-space: nowrap;
		flex-shrink: 0;
		transition: color 0.1s ease;
	}

	.btn-value {
		color: var(--text-primary);
		font-weight: 500;
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
		transition: color 0.1s ease;
	}

	.btn-arrow {
		width: 20px;
		height: 20px;
		color: var(--text-primary);
		mask-image: url("assets/icons/materials_arrow_drop_down.svg");
		transition: color 0.1s ease, transform 0.2s ease;
	}

	.topbar-btn:hover .btn-label,
	.topbar-btn:hover .btn-value,
	.topbar-btn:hover .btn-arrow {
		color: var(--accent-text);
	}

	.dropdown-slot:has(:global(.dropdown-panel.show)) .btn-arrow {
		transform: rotate(-180deg);
	}
</style>