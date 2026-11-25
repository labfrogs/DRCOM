# DR.COM for Windows - Visual Studio Project

A modern Windows recreation inspired by the classic DOS DR.COM / DIRMAGIC file manager.

## Requirements
- Windows 10 or Windows 11
- Visual Studio 2022 (17.8 or newer recommended)
- .NET 8 SDK / .NET 8 Windows Desktop Runtime

## Open and run
1. Extract `DRCOM_Windows.zip`.
2. Open `DRCOM.sln` in Visual Studio 2022.
3. Allow Visual Studio to restore the .NET project.
4. Select **DRCOM** as the startup project.
5. Press **F5**.

## Keyboard commands
| Key | Action |
|---|---|
| F2 | Copy selected files/folders to a chosen folder |
| F3 | View selected file (text or hexadecimal view) |
| F4 | Rename selected item |
| F5 | Delete selected items (permanent; confirmation required) |
| F6 | Edit Read-only, Hidden, System and Archive attributes |
| F7 | Cycle sort: name, extension, size, date |
| F8 | Move to parent directory |
| F9 | Refresh directory |
| F10 | Exit |
| Enter / double-click | Open directory or view file |
| Ctrl+Enter | Launch selected file using its Windows file association |
| Alt+Enter | Show item information |

## Included
- DOS-inspired blue/black screen and monospace directory listing
- Directory navigation and editable path field
- Multi-select file operations
- Copy files and directory trees (copy does not overwrite existing files)
- Rename and permanent delete with confirmation
- Text viewer and hex viewer for binary files (first 2 MB)
- Windows file attributes (R/H/S/A)
- Sorting by name, extension, size and modified date

## Notes and safety
- Delete is permanent and does not use the Recycle Bin.
- Copy creates a uniquely named destination when a file already exists.
- Ctrl+Enter launches the selected file through Windows ShellExecute. Only launch programs you trust.
- Windows does not expose DOS FAT directory-entry first-cluster and reserved-byte fields through ordinary file APIs. The app reports this limitation rather than fabricating those values.
- This is an independent recreation inspired by the documented behavior of the historical utility; it is not the original executable and does not include original proprietary code or assets.
