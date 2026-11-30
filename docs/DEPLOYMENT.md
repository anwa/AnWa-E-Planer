# Deployment

## Build Recipe

Release artifacts are built from the tagged commit in a clean, detached worktree outside the repository. The restore needs the package `AnWaSoft.Design.Wpf` in the local feed `D:\Workspace\Claude\Design\packages` in the version named in `Directory.Packages.props`:

```powershell
git worktree add --detach <scratch>\release-vX.Y.Z vX.Y.Z
cd <scratch>\release-vX.Y.Z
dotnet build -warnaserror
dotnet test
pwsh tools/Build-Installer.ps1
```

`tools/Build-Installer.ps1` publishes the application self-contained for win-x64 into `dist\publish`, checks that the shipped data files are in the publish output, builds the WiX 5 MSI (German setup, culture de-DE) and writes `dist\installer\AnWaEPlaner-Setup-X.Y.Z.msi` and its `.sha256` file. It refuses to overwrite an existing MSI of the same version without `-Force`.

Smoke test: start `dist\publish\AnWa-E-Planer.exe` from the worktree and check that the project dialog opens and the log shows the expected version. Check the MSI read-only (name, version, manufacturer, UpgradeCode, per-machine, files without `.pdb`, the data files, Start menu shortcut). Then copy the MSI and its `.sha256` file into the repository's git-ignored `dist\installer\`, compare the SHA-256 and remove the worktree.

The MSI installs per machine into `C:\Program Files\AnWa-E-Planer` with a Start menu shortcut. Settings, projects, own catalog entries, tables and logs in `%LOCALAPPDATA%\AnWa-E-Planer` are not part of the installation and stay on uninstall. The `UpgradeCode` in `installer/AnWaEPlaner.Installer/Package.wxs` never changes, so a higher version replaces the installed one. The project has no license yet, so the setup shows no license page.

Installing and uninstalling change the machine; the user does it.

## Build Records

| Version | Commit | Date | SDK | MSI SHA-256 | Result |
|---|---|---|---|---|---|
| 0.7.0 | `d2d2cff` | 2026-11-30 | 11.0.100 | `92B7FAD1A57B6C70682FB9A163B7DE7236379592D92E3A597D0EDA3C9A615B21` | Built from the tag in a clean worktree. Build without warnings, 49 tests passed. The published exe starts, logs version 0.7.0 and shows the project dialog (checked through UI automation). MSI properties checked read-only (name AnWa-E-Planer, version 0.7.0, manufacturer, UpgradeCode `E1D53E68-ACEC-4692-90CC-E1D8B88A8623`, per-machine, language 1031, 438 files including the five data files, no .pdb, application icon, Start menu shortcut, no license page); not installed by the agent. Replaces the local test build of 0.7.0 in `dist\installer`. |
| 0.8.0 | `bf78caf` | 2026-11-30 | 11.0.100 | `1E989BD7DF478F87CE87AA3875D50B517CCB93CC303F703A6A0F441CEF0884F6` | Built from the tag in a clean worktree. Build without warnings, 59 tests passed. The published exe starts, logs version 0.8.0 and shows the project dialog (checked through UI automation; no project of the user was opened). MSI properties checked read-only (name, version 0.8.0, unchanged UpgradeCode, per-machine, language 1031, 439 files including the six data files with `installationsmaterial.json`, no .pdb, Start menu shortcut); not installed by the agent. The GUI changes of 0.8.0 were not checked on screenshots, because the installed application was in use with the user's projects. |
| 0.8.1 | `9836de7` | 2026-11-30 | 11.0.100 | `15462E50721F50BA070B59D7995E12F0623478EA3201F35114190DE0610C600F` | Built from the tag in a clean worktree. Build without warnings, 61 tests passed. The published exe started with `ANWA_E_PLANER_DATA` set to a test folder, logged version 0.8.1 and opened a test project in the main window (UI automation); the user's data was not touched. MSI properties checked read-only (name, version 0.8.1, unchanged UpgradeCode, per-machine, language 1031, 439 files, no .pdb, Start menu shortcut); not installed by the agent. |
| 0.8.2 | `b2768dd` | 2026-11-30 | 11.0.100 | `B80E97646B8966BC8134ADF0D1F0DE0898C72ECEB96885980A294C1EFA262668` | Built from the tag in a clean worktree. Build without warnings, 61 tests passed. The published exe, started through a short-lived hidden process in a test data folder, showed the project dialog in front with a taskbar button, logged version 0.8.2 and opened a test project (UI automation); the user's data was not touched. MSI properties checked read-only (name, version 0.8.2, unchanged UpgradeCode, per-machine, language 1031, 439 files, no .pdb, Start menu shortcut); not installed by the agent, so the start from the setup's last page is not verified. |
| 0.8.3 | `01dc1f3` | 2026-11-30 | 11.0.100 | `40EFA248213060F9A99C0367C0D0C73AEE61C136D2696095139D0F867F94F9B9` | Built from the tag in a clean worktree. Build without warnings, 62 tests passed. The published exe, started through a short-lived hidden process in a test data folder, showed the project dialog in front with a taskbar button, logged version 0.8.3 and counted 3 sockets against 10 required in the test living room (UI automation); the user's data was not touched. MSI properties checked read-only (name, version 0.8.3, unchanged UpgradeCode, per-machine, language 1031, 439 files, no .pdb, Start menu shortcut); not installed by the agent. |
| 0.8.4 | `b882f65` | 2026-11-30 | 11.0.100 | `19D84B0B981A1F0848602353D8A81CA2091D01604EA740D660A934209D13E069` | Built from the tag in a clean worktree. Build without warnings, 62 tests passed. The published exe, started in a test data folder with dark theme, logged version 0.8.4, showed the room type "Arbeitszimmer" (not in the table) after switching from another room, and the labels of the combination fields above their values (UI automation and screenshot); the user's data was not touched. MSI properties checked read-only (name, version 0.8.4, unchanged UpgradeCode, per-machine, language 1031, 439 files, no .pdb, Start menu shortcut); not installed by the agent. |
| 0.8.5 | `23ec06d` | 2026-11-30 | 11.0.100 | `0A6C0B397ED0D768D77773153AF83899947AE65DBCF39A3FA7D6C1720B574802` | Built from the tag in a clean worktree. Build without warnings, 67 tests passed. The published exe, started in a test data folder, logged version 0.8.5; a combination dragged with the real mouse by its handle to the bottom edge scrolled the room, the target card was outlined, and the new order was saved in the test project (screenshot); the user's data was not touched. MSI properties checked read-only (name, version 0.8.5, unchanged UpgradeCode, per-machine, language 1031, 439 files, no .pdb); not installed by the agent. |
