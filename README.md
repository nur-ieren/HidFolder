# HidFolder

[日本語](README.ja.md)

A Unity Editor tool for hiding and restoring folders in the Project window.

## Concept

HidFolder was created to reduce clutter in the Unity Project window.

Folders containing tools, packages, or assets that are rarely accessed can make it harder to navigate a large project.

This tool hides selected folders from the Project window without deleting or modifying the underlying files.

## Overview

- **Unity Version:** 2022.3.22f1
- **Hide / Show Menu:** `Assets > Hide Folder`
- **Management Window:** `nur_ieren > HidFolder > Hidden Folders`
- **Settings File:** `UserSettings/HiddenProjectFolders.txt`

## Features

- **Folder Hiding** — Toggles the visibility of selected folders in the Project window.
- **Rename and Move Support** — Uses asset GUIDs to track folders when their paths change.
- **Restore Individual Folders** — Displays hidden folders in a management window and lets you restore them individually.
- **Restore All Folders** — Provides a `Show All` button to restore every hidden folder.
- **File Safety** — Does not delete or modify the actual asset files, `.meta` files, or GUIDs.

## How to use

### Hide a folder

1. Open the Unity Project window.
2. Select one or more folders.
3. Right-click the selection.
4. Choose `Hide Folder`.

If every selected folder is already hidden, the menu item shows a check mark and choosing it shows the folders again. When the selection mixes hidden and visible folders, all selected folders are hidden.

Hidden folders are removed from the Project window tree and cannot be selected there. To show a hidden folder again, use the management window below.

### Restore hidden folders

1. Open `nur_ieren > HidFolder > Hidden Folders`.
2. Find the folder you want to restore.
3. Click `Show` next to that folder.

To restore all hidden folders, click `Show All`.

Folders that no longer exist are shown as `(missing)` with their GUID, and can be removed from the list with `Show`.

The management window language can be switched between English and Japanese with the EN/JP toggle.

## Important notes

- This tool changes the visible Project window tree, not the actual contents of your project.
- Hidden folder GUIDs are saved in `UserSettings/HiddenProjectFolders.txt`, separate from the asset files. This file can be excluded from version control if desired.
- The tool relies on Unity Editor internal APIs through reflection. Changes to Unity's internal Project window implementation may affect compatibility.

## Author

- nur_ieren
- vor_ges

## License

This project is distributed under the [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0) (SPDX: `PolyForm-Noncommercial-1.0.0`).

- Noncommercial use, modification, and redistribution are permitted for personal use, hobbies, research, educational institutions, nonprofit organizations, and public institutions.
- Commercial use, including use for business purposes by companies, is not permitted.
- When redistributing this software, you must include a copy of the license terms (or the URL above) and the following `Required Notice` line.
- This is a source-available license, not an open-source license as defined by the Open Source Initiative (OSI).

`Required Notice: Copyright (C) 2026 vor_ges and nur_ieren`
