<script>
	let { container, value = undefined } = $props();

	const scrollbarEdgePadding = 6;
	const scrollbarMinThumbHeight = 30;

	let thumbEl = $state(null);
	let thumbHeight = $state(0);
	let thumbTop = $state(scrollbarEdgePadding);
	let visible = $state(false);
	let isDragging = $state(false);
	let startY = 0;
	let startScrollTop = 0;

	function getMetrics() {
		const containerH = container.clientHeight;
		const contentH = container.scrollHeight;
		const usableTrackHeight = containerH - scrollbarEdgePadding * 2;
		const h = Math.max((containerH / contentH) * usableTrackHeight, scrollbarMinThumbHeight);
		const maxThumbTop = usableTrackHeight - h;
		return { containerH, contentH, usableTrackHeight, thumbHeight: h, maxThumbTop }; 
	}

	function update() {
		if (!container || !thumbEl) return;
		const { containerH, contentH, thumbHeight: h, maxThumbTop } = getMetrics();

		if (contentH <= containerH) { visible = false; return; }
		visible = true;
		
		const scrollPct = container.scrollTop / (contentH - containerH);
		thumbHeight = h;
		thumbTop = container.offsetTop + scrollbarEdgePadding + scrollPct * maxThumbTop;
	}

	function onMouseDown(e) {
		if (e.button !== 0) return;
		isDragging = true;
		startY = e.clientY;
		startScrollTop = container.scrollTop;
		document.body.style.userSelect = "none";
		document.addEventListener("mousemove", onMouseMove);
		document.addEventListener("mouseup", onMouseUp);
	}

	function onMouseMove(e) {
		if (!isDragging) return;
		const { containerH, contentH, maxThumbTop } = getMetrics();
		if (maxThumbTop <= 0) return;
		const scrollRatio = (contentH - containerH) / maxThumbTop;
		container.scrollTop = startScrollTop + (e.clientY - startY) * scrollRatio;
	}

	function onMouseUp() {
		isDragging = false;
		document.body.style.userSelect = "";
		document.removeEventListener("mousemove", onMouseMove);
		document.removeEventListener("mouseup", onMouseUp);
	}

	$effect(() => {
		if (!container) return;
		container.addEventListener("scroll", update);
		container.addEventListener("input", update);

		const ro = new ResizeObserver(update);
		ro.observe(container);

		const mo = new MutationObserver(update);
		mo.observe(container, { childList: true, subtree: true, characterData: true });

		update();
		return () => {
			container.removeEventListener("scroll", update);
			container.removeEventListener("input", update);
			ro.disconnect();
			mo.disconnect();
		};
	});

	$effect(() => {
		value;
		update();
	});
</script>

<!-- svelte-ignore a11y_no_static_element_interactions -->
<div
	bind:this={thumbEl}
	class="custom-scrollbar"
	class:focused={isDragging}
	style:display={visible ? "block" : "none"}
	style:height="{thumbHeight}px"
	style:transform="translateY({thumbTop}px)"
	onmousedown={onMouseDown}
></div>

<style>
	.custom-scrollbar {
		position: absolute;
		top: 0;
		right: 2px;
		width: 4px;
		background-color: var(--scrollbar-solid);
		border-radius: 6px;
		z-index: 100;
		opacity: 0;
		pointer-events: auto;
		transition: opacity 0.1s ease;
	}

	:global(.scroll-wrapper:hover) > .custom-scrollbar {
		opacity: 0.15;
	}

	:global(.scroll-wrapper:hover) > .custom-scrollbar:hover,
	.custom-scrollbar.focused {
		opacity: 0.3;
	}
</style>