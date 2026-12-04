<script>
	import { modal } from "../stores/modal.svelte";

	const instant = $derived(modal.active !== null && modal.previous !== null);

	let {
		open = false,
		title = "", // Modal header title
		confirmText = "Confirm", // Text for confirm button (null/empty to hide)
		cancelText = "Cancel", // Text for cancel btn (null/empty to hide)
		confirmDisabled = false, // Disable confirm btn
		closeOnBackdrop = true, // Close when backdrop clicked
		closeOnEscape = true, // Close when ESC pressed
		bodyStyle = "", // Inline styles for modal-body (e.g. padding 0 for lists)
		onconfirm, // Confirm callback
		oncancel, // Cancel callback
		onclose, // Close callback
		children, // Modal body content
		footer // Custom footer
	} = $props();

	function cancel() {
		oncancel?.();
		onclose?.();
	}

	function dismiss() {
		onclose?.();
	}

	function handleBackdropClick(event) { 
		if (closeOnBackdrop && event.target === event.currentTarget) {
			dismiss();
		}
	}

	function handleKeydown(event) {
		if (open && closeOnEscape && event.key === "Escape") {
			event.stopPropagation();
			dismiss();
		}
	}
</script>

<svelte:window onkeydown={open ? handleKeydown : undefined} />
<!-- svelte-ignore a11y_click_events_have_key_events -->
<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="modal-backdrop" class:show={open} class:instant onclick={handleBackdropClick}>
	<div class="modal-content" onclick={(e) => e.stopPropagation()}>
		<div class="modal-header">
			<h3>{title}</h3>
			<button class="close-modal-icon" onclick={dismiss}>&times;</button>
		</div>

		<div class="modal-body" style={bodyStyle}>
			{@render children?.()}
		</div>

		<div class="modal-footer">
			{#if footer}
				{@render footer()}
			{:else}
				{#if confirmText}
					<button class="ui-btn ui-btn-primary" disabled={confirmDisabled} onclick={onconfirm}>{confirmText}</button>
				{/if}
				{#if cancelText}
					<button class="ui-btn ui-btn-ghost" onclick={cancel}>{cancelText}</button>
				{/if}
			{/if}
		</div>
	</div>
</div>

<style>
	.modal-backdrop {
		visibility: hidden;
		opacity: 0;
		position: fixed;
		inset: 0;
		background-color: var(--backdrop-modal);
		z-index: 1500;
		display: flex;
		align-items: center;
		justify-content: center;
		transition: visibility 0.2s, opacity 0.2s ease-in;
	}

	.modal-backdrop.show {
		visibility: visible;
		opacity: 1;
	}

	.modal-backdrop.instant,
	.modal-backdrop.instant .modal-content {
		transition: none;
	}

	.modal-content {
		background-color: var(--bg-panel);
		border-radius: 4px;
		width: 400px;
		max-height: calc(100vh - 32px);
		display: flex;
		flex-direction: column;
		transform: scale(0.95);
		transition: transform 0.1s ease-in;
	}

	.modal-backdrop.show .modal-content {
		transform: scale(1);
	}

	.modal-header {
		display: flex;
		justify-content: space-between;
		align-items: center;
		border-bottom: 1px solid var(--border-color);
		padding: 16px;
	}

	.modal-header h3 {
		margin: 0;
		font-size: 15px;
		font-weight: 600;
	}

	.close-modal-icon {
		background: transparent;
		border: none;
		color: var(--text-muted);
		font-size: 20px;
		cursor: pointer;
		line-height: 1;
		padding: 0;
		transition: color 0.1s ease;
	}

	.close-modal-icon:hover {
		color: var(--accent);
	}

	.modal-body {
		display: flex;
		flex-direction: column;
		gap: 12px;
		padding: 16px;
		min-height: 0;
		overflow-y: auto;
	}

	.modal-footer {
		display: flex;
		justify-content: flex-end;
		gap: 8px;
		border-top: 1px solid var(--border-color);
		padding: 16px;
	}

	.modal-footer :global(.ui-btn) {
		padding: 6px 8px;
	}

	.modal-footer :global(.ui-btn-primary) {
		font-weight: 500;
	}

	.modal-footer :global(.ui-btn-primary:disabled) {
		opacity: 0.6;
	}
</style>