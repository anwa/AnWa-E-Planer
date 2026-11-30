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
