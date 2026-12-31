# RocketDock compatibility

[Home](../README.md) · [User guide](guide.md)

OrbitDock is an independent x64 Windows application. You can run it without RocketDock.

## Migration

For an existing profile, use **Shortcut profiles → Import RocketDock Settings.ini** to read a portable profile or **Import from RocketDock** to import the registry again. See [migration steps](guide.md#import-another-rocketdock-layout). On first run, the dock reads `HKCU\Software\RocketDock\Icons` when present. It imports names, commands, arguments, working directories, image references, ordering and separators. A missing executable under Program Files (x86) is checked at the equivalent Program Files path. The original registry entries are left intact.

OrbitDock's portable Settings.ini has its own schema. Do not replace a RocketDock INI with it. Check launch modes and instance preferences after import. OrbitDock imports per-item overrides and the second Recycle Bin image. Plug-in configuration and window behavior may need to be set again.

## Themes

The eight built-in themes include Graphite, Ice, Northern Lights, Lavender, Coal, Chrome, Midnight Glass and Walnut. For classic skins, OrbitDock checks the local RocketDock Skins directory under Program Files (x86). It reads background.ini, separator.ini and their referenced images. The source images remain on your PC.

In a local comparison with RocketDock 1.3.5, the same 34 shortcuts and six separators were displayed using CrystalXP.net at 24 and 30 pixels. Panel dimensions were close at both sizes. Pixel rounding, icon extraction and magnification can change individual positions. All 30 installed classic skin folders loaded in that test. Third-party skins may vary.

## Known differences

- English, Russian and Ukrainian are available in General. Choose Save to apply the language.
- Minimized windows use DWM thumbnails with an icon fallback. Windows retains taskbar entries.
- Window matching uses executable paths, the saved targets of local .lnk files, or packaged application IDs. The running indicator skips UNC shortcut files. Shared host processes and elevated apps may behave differently.
- The [optional x86 bridge](build.md#optional-32-bit-docklets) runs a separate process for each legacy docklet. RocketClock has been tested. A separate 32-bit callback probe verifies drag-and-drop, tile bounds, alignment, mouse lock, long presses, double-clicks, menu actions and helper shutdown. Other DLLs may require callbacks the bridge does not implement. The preview does not bundle original RocketDock plug-ins.
- The Store picker lists installed packaged apps exposed by Windows. It does not download apps.
