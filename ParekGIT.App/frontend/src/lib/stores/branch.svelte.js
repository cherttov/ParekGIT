export const branch = $state({
	name: "",
	revision: "",
	isDetached: false,
	hasUpstream: false,
	remoteBranch: "",
	commitsAhead: 0,
	commitsBehind: 0,
	hasLicense: false,
	hasGitIgnore: false,
	hasGitAttributes: false,

	setBranchFiles(files) {
		this.hasLicense = !!files?.hasLicense;
		this.hasGitIgnore = !!files?.hasGitIgnore;
		this.hasGitAttributes = !!files?.hasGitAttributes;
	},

	reset() {
		this.name = ""; this.revision = "";
		this.isDetached = false; this.hasUpstream = false; this.remoteBranch = "";
		this.commitsAhead = 0; this.commitsBehind = 0;
		this.hasLicense = false; this.hasGitIgnore = false; this.hasGitAttributes = false;
	}
});