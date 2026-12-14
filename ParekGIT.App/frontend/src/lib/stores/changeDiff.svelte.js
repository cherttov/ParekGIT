export const changeDiff = $state({
	filePath: "",
	diffText: "",
	loading: false,

	reset() { this.filePath = ""; this.diffText = ""; this.loading = false; }
});