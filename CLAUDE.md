# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Ansroled is an Avalonia 12 desktop app (.NET 11, C#) that shows all files of an Ansible role (tasks, defaults, vars, meta, templates, handlers, files) side by side in one editor window. Linux is the primary target; Windows and macOS are untested.

## Commands

```bash
dotnet build                      # from the repo root (Ansroled.sln)
dotnet run --project Ansroled     # run the app
pupnet --kind appimage            # build the AppImage into Deploy/bin (needs: dotnet tool install -g KuiperZone.PupNet, and appimagetool-x86_64.AppImage in the PATH)
```

There is no test project and no linter configuration.

## Releasing

See "Releases" in the README. `.github/workflows/release.yml` runs on a pushed version tag and fails unless `Ansroled.csproj` has the matching `<Version>` (tag `1.1` → `1.1.0`) and `CHANGELOG.md` has a `## 1.1 (date)` section, which becomes the release notes. `AppVersionRelease` in `Ansroled.pupnet.conf` is only a placeholder that the workflow overrides. The About dialog shows the assembly version.

## Architecture

**Two MVVM libraries are combined.** CommunityToolkit.Mvvm provides `[ObservableProperty]` and `[RelayCommand]`; ReactiveUI is used only for `Interaction<,>`, `ReactiveWindow<T>`/`WhenActivated` and one `WhenAnyValue`. It comes in through the `ReactiveUI.Avalonia` package; do not reference `ReactiveUI` directly, because a version newer than the one that package was built with crashes at startup. `WhenAnyValue` is source-generated, so a property it observes must be declared as a partial property (`[ObservableProperty] public partial ...`), not as an `[ObservableProperty]` field. AXAML uses compiled bindings, so views and templates need a correct `x:DataType`.

**View model hierarchy:** `MainWindowViewModel` → `RoleViewModel` (one per role folder, its `Files` dictionary holds one `ObservableCollection<EditorViewModel>` per sub-folder, keyed by `Editor`) → `EditorViewModel` (one tab) → `AnsibleFile` (an Avalonia `IStorageFile` plus an AvaloniaEdit `TextDocument`). Opening a project folder treats every direct sub-folder as a role and eagerly reads the content of all its files. Only files directly inside the seven role sub-folders are loaded; nested directories are ignored.

**Editor panes:** the seven `EditorPaneViewModel`s in `MainWindowViewModel` exist once per window; selecting a role swaps their `Files`. Each is shown by an `EditorPaneView` (tabs, `TextEditor`, TextMate installation), which sets grammar and document in code when the selected tab changes.

The `Editor` enum ties the panes to the role sub-folders. Its `[StringValue]` attribute holds the folder name on disk; `RoleEditors.Folders` lists all values except `All`. Adding an editor means touching:
- `Common/Editor.cs`
- `MainWindowViewModel`: a pane property, and its position in `Panes`
- `MainWindow.axaml`: an `EditorPaneView` element and a View menu entry
- `Common/GridSetting.cs` and the `EditorGrid` columns, as all slots are taken

**Syntax highlighting** (`Common/Highlighting`): `HighlightingService.GetScope` selects the grammar by file name. It strips `.j2` first, so a template uses the grammar of the file it generates; unknown types fall back to YAML. `AnsibleRegistryOptions` injects `Assets/Grammars/jinja.tmLanguage.json` into every grammar, because TextMateSharp ships no Jinja grammar.

**Editor layout:** `GridSetting` defines fixed slots `Box0`–`Box6`. Tasks always occupies `Box0`; toggling another editor hides it and re-packs the remaining visible ones into consecutive slots. A lone editor in the last column spans both rows. `SideEditorCount` tells `MainWindow.axaml.cs` (`UpdateEditorGrid`) how many columns and splitters to show; unneeded columns are collapsed to width 0 rather than removed, so the slot indices stay valid.

**Dialogs:** `MainWindowViewModel` exposes an `Interaction<TDialogViewModel, TResponse?>` per dialog, and `MainWindow.axaml.cs` registers a handler that opens the window from `Dialogs/`. The dialog's view model returns its result through its own `CloseDialog` interaction, which the dialog's code-behind turns into `Close(result)`. Results are records in `Common/DialogResponses`; `null` means cancelled.

**Services:** `IFolderService` and `IFilesService` wrap Avalonia's `StorageProvider`, which needs the main window, so they are registered in `App.OnFrameworkInitializationCompleted` after the window is created. They are not constructor-injected: resolve them through `ServiceHelper.Current` when needed, never in the `MainWindowViewModel` constructor, where they do not exist yet.

**Design-time support:** constructors check `Design.IsDesignMode` to supply sample data (`DesignDataHelper`, `AnsibleFile.CreateForDesign`) and to skip interaction registration, which breaks the IDE previewer. Keep these guards.

**Dev menu:** the "Dev" menu is visible only in Debug builds (`BuildConfigHelper.IsDebug`). Its "Load Data" command opens a path hard-coded for the author's machine, `~/Projects/theaxelander/ansible-roles/roles`.
