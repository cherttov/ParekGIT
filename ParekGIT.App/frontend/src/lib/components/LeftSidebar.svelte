<script>
	import { repo } from "../stores/repo.svelte.js";
	import { fetchRepo, publishBranch, pullRepo, pushRepo } from "../ipc/commands.js";
	import { modal } from "../stores/modal.svelte.js";
	import { branch } from "../stores/branch.svelte.js";
	import { contextMenu } from "../stores/contextMenu.svelte.js";
	import { addFileMenuItems } from "./menus/addFileContextMenu.js";

	const hasRepo = $derived(repo.path !== "");

	let fetchIconEl = $state(null);
	let fetchAnim = null;
	let animFrom = -45;
	let animTo = 315;
	let wasFetching = false;

	const syncState = $derived.by(() => {
		if (!hasRepo || !branch.name || branch.isDetached || !repo.hasRemote) return "none";
		if (!branch.hasUpstream) return "publish";
		if (branch.commitsBehind > 0) return "pull";
		if (branch.commitsAhead > 0) return "push";
		return "up-to-date";
	});

	const syncTitle = $derived.by(() => {
		const plural = (n) => (n === 1 ? "" : "s");
		switch (syncState) {
			case "publish":    return "Publish branch";
			case "pull":       return `Pull ${branch.commitsBehind} commit${plural(branch.commitsBehind)}`;
			case "push":       return `Push ${branch.commitsAhead} commit${plural(branch.commitsAhead)}`;
			case "up-to-date": return "Up to date";
			default:           return "";
		}
	});

	function currentFetchAngle() {
		if (!fetchAnim) return -45;
		const progress = fetchAnim.effect?.getComputedTiming().progress ?? 0;
		const deg = animFrom + progress * (animTo - animFrom);
		const offset = ((deg + 45) % 360 + 360) % 360;
		return -45 + offset;
	}

	function pushPullPublish() {
		if (syncState === "publish") publishBranch();
		else if (syncState === "pull") pullRepo();
		else if (syncState === "push") pushRepo();
	}

	$effect(() => {
		const isFetching = repo.fetching;
		if (!fetchIconEl || isFetching === wasFetching) return;
		wasFetching = isFetching;

		const angle = currentFetchAngle();
		fetchAnim?.cancel();

		if (isFetching) {
			animFrom = angle;
			animTo = angle + 360;
			fetchAnim = fetchIconEl.animate(
				[{ transform: `rotate(${animFrom}deg)` }, { transform: `rotate(${animTo}deg)` }],
				{ duration: 1000, iterations: Infinity }
			);
		} else {
			animFrom = angle;
			animTo = 315;
			const remaining = (315 - angle) / 360;
			const anim = fetchIconEl.animate(
				[{ transform: `rotate(${angle}deg)` }, { transform: `rotate(315deg)` }],
				{ duration: Math.max(80, remaining * 800), easing: "cubic-bezier(0.25, 0.45, 0.45, 0.95)" }
			);
			fetchAnim = anim;
			anim.onfinish = () => {
				if (fetchAnim === anim) fetchAnim = null;
			};
		}
	});
</script>

<div class="sidebar">
	<!-- Add Btn -->
	<button class="sidebar-btn" title="Add file"
			disabled={!hasRepo || !branch.name || branch.isDetached ||
					  (branch.hasLicense && branch.hasGitIgnore && branch.hasGitAttributes)}
			onclick={(e) => contextMenu.open(e, addFileMenuItems(branch))}>
		<div class="ui-icon btn-icon icon-add"></div>
	</button>

	<!-- Merge Btn -->
	<button class="sidebar-btn" title="Merge branch"
			disabled={!hasRepo || !branch.name || branch.isDetached}
			onclick={() => modal.open("branch-merge", { targetBranch: branch.name })}>
		<div class="ui-icon btn-icon icon-merge"></div>
	</button>

	<!-- Todo Btn -->
	<button class="sidebar-btn" title="Todo list"
			disabled={!hasRepo || !branch.name || branch.isDetached}
			onclick={() => modal.open("todo")}>
		<div class="ui-icon btn-icon icon-todo"></div>
	</button>

	<!-- Config Btn -->
	<button class="sidebar-btn" title="Repository config (name/email)"
			disabled={!hasRepo}
			onclick={() => modal.open("config")}>
		<div class="ui-icon btn-icon icon-config"></div>
	</button>

	<!-- Push/Pull/Publish Btn -->
	<button class="sidebar-btn" title={syncTitle}
			class:push={syncState === "push"}
			class:pull={syncState === "pull"}
			class:publish={syncState === "publish"}
			disabled={syncState === "none" || syncState === "up-to-date"}
			onclick={pushPullPublish}>
		<div class="ui-icon btn-icon icon-pushpullpublish"></div>
	</button>

	<!-- Stash Btn -->
	<button class="sidebar-btn" title="Stash"
			disabled={!hasRepo || !branch.name}
			onclick={() => modal.open("stashes")}>
		<div class="ui-icon btn-icon icon-stash"></div>
	</button>

	<!-- Fetch Btn -->
	<button class="sidebar-btn" title="Fetch from remote"
			class:fetching={repo.fetching}
			disabled={!hasRepo || !repo.hasRemote}
			onclick={fetchRepo}>
		<div class="ui-icon btn-icon icon-fetch" bind:this={fetchIconEl}></div>
	</button>

	<!-- Settings Btn -->
	<button class="sidebar-btn btn-settings" title="Settings"
			onclick={() => modal.open("settings")}>
		<div class="ui-icon btn-icon icon-settings"></div>
	</button>

	<!-- Account Btn -->
	<button class="sidebar-btn" title="Account (global git config)"
			onclick={() => modal.open("account")}>
		<div class="ui-icon btn-icon icon-account"></div>
	</button>
</div>

<style>
	.sidebar {
		width: 48px;
		background-color: var(--bg-deep);
		display: flex;
		flex-shrink: 0;
		flex-direction: column;
	}

	.sidebar-btn {
		width: 100%;
		aspect-ratio: 1 / 1;
		padding: 0;
		display: flex;
		align-items: center;
		justify-content: center;
		background-color: transparent;
		border: none;
		color: var(--text-muted);
		transition: background-color 0.2s ease-in;
	}

	.sidebar-btn:hover {
		color: var(--accent);
	}

	.sidebar-btn:disabled {
		opacity: 0.4;
		pointer-events: none;
	}

	.btn-settings {
		margin-top: auto;
	}

	.btn-icon {
		width: 24px;
		height: 24px;
		transition: color 0.1s ease, transform 0.5s ease-out;
	}

	.icon-add					{ mask-image: url("assets/icons/materials_add.svg"); }
	.icon-merge					{ mask-image: url("assets/icons/materials_merge_type.svg"); }
	.icon-todo					{ mask-image: url("assets/icons/materials_assignment.svg"); }
	.icon-config				{ mask-image: url("assets/icons/materials_user_attributes.svg"); }
	.icon-pushpullpublish		{ mask-image: url("assets/icons/materials_arrow_upward.svg"); }
	.icon-stash					{ mask-image: url("assets/icons/materials_box.svg"); }
	.icon-account				{ mask-image: url("assets/icons/materials_person.svg"); }
	.icon-settings				{ mask-image: url("assets/icons/materials_settings.svg"); }

	.icon-fetch {
		transform: rotate(-45deg);
		mask-image: url("assets/icons/materials_cached.svg");
	}

	.sidebar-btn.push .icon-pushpullpublish { transform: rotate(0deg); }
	.sidebar-btn.pull .icon-pushpullpublish { transform: rotate(180deg); }
	.sidebar-btn.publish .icon-pushpullpublish {
		mask-image: url("assets/icons/materials_publish.svg");
		transform: rotate(0deg);
	}

	.sidebar-btn.fetching {
		background-color: var(--bg-active);
		color: var(--accent);
		pointer-events: none;
	}
</style>