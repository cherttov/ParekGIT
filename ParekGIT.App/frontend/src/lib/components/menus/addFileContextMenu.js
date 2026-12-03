import { modal } from "../../stores/modal.svelte";

export function addFileMenuItems(b) {
	return [
		{
			label: "Add LICENSE...",
			disabled: b.hasLicense,
			onclick: () => modal.open("file-add-license")
		},
		{
			label: "Add .gitignore...",
			disabled: b.hasGitIgnore,
			onclick: () => modal.open("file-add-gitignore")
		},
		{
			label: "Add .gitattributes...",
			disabled: true,
			onclick: () => {}
		},
	];
}