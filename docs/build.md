# Build and test

[Home](../README.md) · [User guide](guide.md)

## Requirements

Use 64-bit Windows and the .NET Framework 4.8 runtime with the framework compiler in `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`. The build uses Windows PowerShell, WPF and Windows Forms. It requires no NuGet restore.

## Compile

Close any copy of the executable running from this checkout. In the repository root run

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\build.ps1
```

The script produces two x64 executables in the repository root. Keep them together. If the compiler reports a missing reference, check that you are using the full Windows .NET Framework installation.

## Verify

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\tests\smoke.ps1
```

The smoke test needs an interactive desktop and Windows Calculator. It creates a temporary profile, invokes the Store picker through the dock menu, verifies the saved application ID and icon, and checks that the UI timer kept ticking. It also tests closing the picker without making a selection. A failed test leaves its temporary files available for inspection.

For a manual regression pass, move the dock to each screen edge, compare a narrow and wide layout, preview a caption, cancel a theme change, and restart after saving a second layout. Verify that global shortcuts are released on exit.

## Source map

| File | Responsibility |
| --- | --- |
| Orbit.cs | Window, launch commands, first-run import and layout |
| Effects.cs, Captions.cs | Motion, settings, label rendering and window layers |
| Style.cs | Theme rendering, profiles, search and shortcut editing |
| Windows.cs | Window discovery, activation, hotkey and startup |
| Drop.cs | Drag and drop, Recycle Bin state and item actions |
| Portable.cs | Local XML and portable INI persistence |
| Picker.cs | Separate Windows Forms process for installed packaged apps |

The picker writes the selected application ID and display name to a per-request file. The dock checks the child process asynchronously and reads the result after exit. Closing the picker without a result leaves the layout unchanged.

## Make a portable ZIP

After compiling, run the following command from the checkout root.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\package.ps1
```

Extract `outputs\OrbitDock-Portable-x64.zip` into a new writable folder. It includes a starter Settings.ini, both executables and English documentation. Avoid extracting the preset over a customized portable profile.

## Optional 32-bit docklets

The main dock and picker build without a native toolchain. To add experimental support for legacy ObjectDock modules, use Zig 0.13.0 on Windows.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\bridge.ps1 -Zig C:\Tools\zig\zig.exe
```

This creates an x86 Bridge.exe next to OrbitDock.exe. Run the packaging script again to include it. The bridge uses the existing DLLs and artwork under the local RocketDock installation. The package contains no original docklet binaries.

Open **Add item → Доклеты → RocketClock** to add the clock when installed. Each instance has its own process, memory-mapped frame and settings file. Removing the tile closes its helper. An unresponsive module does not have to return from its callback before the dock can handle input.

A separate process is not a security sandbox. A module runs as the current user. Load only trusted DLLs. Other modules require confirmation and may need a manual restart from their context menu after relaunch. RocketClock has been exercised end to end. The included test module also checks file drops, geometry and interaction callbacks. Other modules may require additional support.

The bridge tracks each tile’s screen bounds, dock edge, alignment and visibility. Use **Docklet menu** to invoke a module’s right-click handler. OrbitDock keeps its panel commands in the same context menu. Legacy modules can request attention or suspend magnification while they show a dialog.

### Verify the installed clock

To exercise the original clock on a PC where you already have a trusted RocketDock installation, opt in with the installation path. The check loads that installation's 32-bit RocketClock, waits for two different rendered frames and checks the helper exit code. It puts the test configuration in the temporary test directory.

~~~powershell
.\tests\bridge.ps1 -Zig C:\Tools\zig\zig.exe -ClockRoot 'C:\Program Files (x86)\RocketDock'
~~~

### Verify bridge callbacks

Build the optional bridge, then run the following command in the checkout root.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\tests\bridge.ps1 -Zig C:\Tools\zig\zig.exe
```

This builds a small x86 test module in an isolated folder. It checks Unicode filenames and spaces, invalid paths, oversized transfers, edge and placement information, attention and mouse lock requests, the right-click callback and process shutdown. The test uses synthetic file names and reads no dropped file contents.

## Verify the five additional features

Run the desktop checks on an interactive Windows desktop after the smoke test.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\tests\desktop.ps1
```

| Feature | Verification |
| --- | --- |
| Store shortcuts | The smoke test chooses Calculator, checks the cached icon, and cancels a second selection while the UI timer keeps ticking. |
| Search | The desktop test filters a real search dialog by title, command path and application ID. An unmatched query clears the selection. |
| Shortcut profiles | The test saves a five-item profile, changes the active list, reloads the profile from disk and restores the saved list. |
| Undo | The test reverses a profile switch, a pinned app and a separator move. |
| Day and night scheduling | The test checks both boundaries and an interval crossing midnight. |

The desktop suite also renders the eight built-in themes and checks zoom with scroll overflow at all four edges. It uses a separate profile under the system temporary directory. The icon-library check uses locally installed RocketDock images when available.

## Visual and interaction checks

The desktop suite checks the five hover modes on a five-item panel, then moves the panel to each screen edge and measures the slide to the three-pixel reveal area and back. It also measures zoom near both ends of an overflowing row. The Alt+Tab checks read the extended styles of the visible native window on startup, after hiding and restoring it, while preferences are open, and on all four edges. They do not capture the Windows switcher itself.

The skin test discovers local RocketDock backgrounds. It verifies decoded bitmap slices and renders the panel for each entry. Check the **Installed skins exercised** line in the log. A count of zero means there were no local skins to exercise. To compare against the original, use identical shortcuts, separators, icon size and screen edge, then compare the two panel captures at native resolution. Keep local captures with personal shortcuts outside the public repository.