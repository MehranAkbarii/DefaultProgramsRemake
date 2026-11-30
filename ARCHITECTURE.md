# Architecture

Layers, from the inside out. Dependencies only point inwards.

| Layer | Folder / namespace | Knows about | Responsibility |
|---|---|---|---|
| Core | `Core` | nothing (no WinForms, registry, UWP) | domain types (`AppEntry`, `Association`, `AssociationState`, `AppDefaults`), ports (`IAppSource`, `IAppCatalog`, `IAssociationDetailsProvider`, `IDefaultsWriter`), `AppCatalog`, `AppDefaultsService` |
| Presentation | `Presentation` | Core | `MainPresenter`, `ChooseDefaultsPresenter`, view/launcher interfaces |
| Infrastructure | `Infrastructure` | Core, `libs/FileAssociationLiberary` | adapters: `UwpAppSource`, `RegisteredProgramSource`, `BrowserAppSource`, `LibraryAssociationDetailsProvider`, `SetUserFtaDefaultsWriter`, `StaThreadExecutor` |
| UI | `UI` | Presentation, Core | WinForms views in the classic Windows 7 / 8.1 style: `MainForm` (Set Default Programs), `ChooseDefaultsForm` (Set Program Associations) |
| Composition root | `Program.cs` | everything | wires the concrete classes together |

Adding a new kind of app = one new `IAppSource` plus one line in `Program.cs`.

## The two features
(`ChooseDefaultsPresenter` saves with `AppDefaultsService.ApplyAsync`: checked associations are set, previously-default ones that were unchecked are unset with `SetUserFTA del`, which removes the UserChoice key so Windows falls back to its own default.)

- *Set this program as default*: `AppDefaultsService.SetAsync` with every association of the app.
- *Choose defaults for this program*: the same call with the associations the user checked.
Each association is written by `SetUserFtaDefaultsWriter` (one SetUserFTA call per association) and counts as done only when Windows then reports the ProgID as the current default.

## Threading
All blocking work (registry, UWP manifests, COM, SetUserFTA) runs on one dedicated STA thread (`StaThreadExecutor`), so the UI never freezes.
