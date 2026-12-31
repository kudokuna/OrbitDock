# OrbitDock user guide

[Home](../README.md) · [Build and test](build.md) · [Compatibility](compatibility.md)

## First launch

OrbitDock places a dock at the top of the primary monitor. If you already use RocketDock, close it first so the panels do not overlap. OrbitDock reads the current user's RocketDock registry entries only when creating a new profile. Changes are saved separately.

If there is no previous profile or usable import, you get This PC, Documents, Downloads, Windows Settings and Recycle Bin. Select **Профили ярлыков → Стандартные 5 значков** to try this layout later. Save your current list as a profile first if you want to switch back after restarting. You can also undo the change immediately.

For a separate portable copy, run the packaging script in the [build guide](build.md) and extract its ZIP into a new folder. Its preset takes precedence over the local profile, leaving the local layout unchanged.

Right-click an icon or empty panel space to open the menu. Under **General → Language after saving**, choose English, Russian or Ukrainian and save. Auto follows the Windows display language, with Russian as the fallback.

| English action | On screen |
| --- | --- |
| Add item → Store app | Добавить элемент → Приложение из Store |
| Icon properties | Свойства значка… |
| Remove shortcut | Убрать с панели |
| Dock settings | Настройки панели… |
| Find an item | Найти на панели… |
| Undo | Отменить изменение |
| Shortcut profiles | Профили ярлыков |
| Lock icons | Закрепить значки |
| Close | Закрыть OrbitDock |

## Pin and launch

1. Open **Add item → Store app**. Type part of an installed app's name.
2. Double-click a match or press Enter. Escape cancels the picker.
3. Click the new icon. OrbitDock uses the Windows application ID to launch it.

For desktop shortcuts, drag files onto **+** or hold Shift while dropping. Drag icons to reorder them. Drag a shortcut off the dock to unpin it. The original file stays in place. Hold Ctrl when starting a drag to move or unpin a locked shortcut or separator. Enabling separator movement by itself only unlocks reordering.

Dropping files onto the center of a program, folder or Recycle Bin icon opens an action menu. You can open the files in the program, copy them into the folder or send them to the Recycle Bin. Check the destination before confirming. Undo only restores the dock layout. It cannot reverse file operations.

Use **Icon properties** to change a title, image, arguments, working directory or window state. The last selector controls whether a shortcut follows the global setting, activates an existing window or launches a new instance.

## Adjust the panel

| Settings page | Controls |
| --- | --- |
| Значки · Icons | Base size, rendering quality, hover mode, maximum zoom, neighbors and duration |
| Анимация · Animation | Bounce or flash on launch, duration and preview |
| Автоскрытие · Auto-hide | Show and hide delays, movement duration and raise on hover |
| Положение · Position | Edge, manual width, spacing, offsets and window layer |
| Стиль · Style | Theme, opacity and scheduled night theme |
| Подписи · Captions | Font, colors, outline, shadow and live preview |
| Общие · General | Startup, portable storage, minimized windows, running indicators, activation and hotkey |

Click **Сохранить** to save or **Отмена** to discard. The default width follows the icon count and size. For a fixed width, enable **Задать ширину панели вручную** and set a percentage of the monitor's work area. Scroll the wheel if the icons overflow. Use **Монитор** in the context menu to move the panel to another display.

Right-click the dock and choose **Monitor → All monitors** to span adjacent screens. Top and bottom docks span side-by-side work areas. Left and right docks span vertically stacked work areas. OrbitDock uses their shared height or width to keep the entire strip visible. Select one monitor to return to a single display.

If auto-hide is enabled, move the pointer to the dock edge within its horizontal or vertical span. For a bottom dock, use the edge immediately above the Windows taskbar. Press Ctrl+Alt+R to hide the dock and pause its rendering timers and window scans. Press it again to refresh the dock and resume monitoring. Enable this shortcut in General. When settings are open, the shortcut focuses that dialog. Only one program can own that shortcut at a time.

## Save and recover

Layout profiles store lists of shortcuts. Loading a profile replaces the current list. Use Undo during the same session to return to the previous list.

The default settings file is `%LOCALAPPDATA%\OrbitDock\dock.xml`. Its previous revision is `dock.xml.bak`. If the primary profile is missing or damaged, OrbitDock checks its backup and asks before making changes. Answer No to exit with the files untouched. With a valid backup, Yes restores that revision. If both copies are unreadable, Yes creates the five starter shortcuts. The unreadable original is kept beside its replacement with a timestamp and the .damaged suffix. Close OrbitDock before restoring a backup manually. Keep a separate copy of the current file first.

For a portable setup, enable **Settings.ini** in General and save. Copy the entire program folder to a writable destination. Paths inside it can use the portable root. External applications, local skins and packaged apps must still exist on the destination PC. Turning off portable mode copies the profile back and renames the old INI with a timestamp and a `.disabled` suffix.

Profiles contain paths and launch arguments. Keep them out of public bug reports.

### Optional clock

If Bridge.exe and a local RocketDock installation are available, look under **Добавить элемент → Доклеты → RocketClock**. The clock runs in a separate process. Right-click its icon to open the configuration command or restart it. Removing the shortcut stops that instance.

## Browse your icons

Right-click a shortcut, choose **Icon properties** and click **Library** beside the image field. Choose a folder from the list or press **+** to add your own. Choose **Subfolders** to browse one level deeper or press **↑** to return to the parent folder. Browsing leaves the list of saved folders intact. Type part of a filename in the current folder, check the preview and click **Choose**. Save the shortcut to keep the selection. The minus button removes a folder from the list and leaves its files on disk. The gallery shows up to 500 matches at a time. Use a more specific search for larger collections.

The Recycle Bin has separate selectors for its empty and full states. On a portable installation, keep your custom pictures inside the program folder so that the profile can store relative paths.

## Minimized windows

Enable **General → Show minimized windows on the dock** and **Show window thumbnails**. A new tile slides in from the desktop and fades into place over 240 ms. Enable **Disable minimize animation** to display it immediately. Drag a thumbnail between shortcuts to change its position. Click to restore the window. The context menu offers Restore and Close window. Closing requests a normal close so the program can prompt about unsaved changes. Dragging a thumbnail off the dock leaves the window open. Hold Ctrl as you minimize to skip the dock once. Ctrl+Alt+Shift toggles a persistent exclusion. Clear exclusions on the General page to restore eligibility.

## Add a local skin

In **Style**, click **Open skins folder**. Make one subfolder per theme, put its images and INI files directly inside that folder, then choose **Reload themes**. Select the new entry under **Dock theme**. Cancel restores the previous theme. Save keeps your choice. The folder is under %LOCALAPPDATA%\OrbitDock\Skins for a normal installation and beside the executable under Skins for a portable profile.

For a minimal background.ini, use a PNG that has fixed corners and a stretchable center.

```ini
[Background]
Image=panel.png
LeftMargin=8
RightMargin=8
TopMargin=8
BottomMargin=8
```

An optional separator.ini can specify a second image under [Separator] with Image=separator.png. The default divider appears when this file is missing.

## Move a separator

Right-click a tile and choose **Add item → Separator**. Point at the space around the line until it highlights. Hold the left button and drag toward the location you want. The blue edge shows whether the separator will land before or after the target. This also works at the ends of a classic dock and on vertical panels. With icons locked, right-click the line and enable **Allow moving separators** to move dividers independently. Hold Ctrl for a one-time move. Use **Undo layout change** to reverse the last move.

## Zoom on a crowded panel

When the icons exceed your chosen width, scroll with the mouse wheel. Hover over a visible icon to magnify it. The dock keeps your scroll position as the neighboring icons spread out and then return to their original size. Zoom works on all four edges. If a single enlarged icon would exceed the viewport, OrbitDock limits its size to the available space. Choose **No zoom** in the Icons tab to disable this effect.

## Pass files to a docklet

Drag files over the center of a trusted docklet. If the module accepts files, choose **Send files to docklet** to pass the names to that module. The module determines how it handles the files. Hold Shift to pin shortcuts instead. The bridge limits the file list to 64 KiB in UTF-16, including terminators. A busy helper accepts one batch at a time.

## Import another RocketDock layout

Open the right-click menu and expand **Shortcut profiles**. Choose **Import from RocketDock** to read the current Windows account, or **Import RocketDock Settings.ini** for a portable installation. Check the shortcut and separator counts before confirming. OrbitDock saves a separate named layout. Open **Shortcut profiles** again, select the new entry and choose **Load** to use it. Choose **Undo layout change** to go back.

The importer reads the Icons section. It accepts Unicode, UTF-8, and text in the Windows system code page. It preserves launch arguments, window mode, per-item activation, folder paths, separators and both Recycle Bin images. Relative image paths use the directory containing the selected INI. Review shortcut targets and arguments before launching imported files. Third-party native modules require approval in the docklet menu. Keep the old folder available for linked images.

## Running markers and removal effects

Classic skins can supply Indicator.png and Poof.png in their folder. The indicator appears when **General → Mark running programs** is enabled. A removal strip consists of square frames arranged in a single row or column. OrbitDock reads up to 120 frames. Classic themes also check the installed RocketDock Defaults folders for the local images. Modern themes use a blue marker and a fading particle effect.

To disable the effect, open **Animation → Animate shortcut removal**. OrbitDock also follows the Windows client animation preference. Removing a tile leaves the target file in place. Use **Undo layout change** to put it back.

## Windows shortcuts and existing instances

Right-click a pinned Windows shortcut and choose **Icon properties**. In the instance selector, choose **Always activate an existing window** to bring the first matching window forward. A shortcut to a desktop executable can match a running process by its saved target. OrbitDock still launches the original .lnk, preserving its arguments and working directory.

When the running-window scan is active, right-click a pinned program and expand **Open windows**. Select a title to restore or close just that window. Windows can ask you to save work before closing it. **Windows properties** opens the native property sheet. **Open target location** reveals the file pointed to by a local shortcut.

To pin a shortcut to a folder, drag it onto the plus sign. Dropping a file on that shortcut lets you copy it to the destination. For a link to a program, choose **Open with** to pass files to the application.

## Blank icons and default images

Choose **Add item → Blank icon** to reserve a position. Click the tile to enter a file, folder or web address. Leave the original placeholder title to use the file name or website host automatically.

In **Icon properties**, preview the selected image and use **Default icon** to restore the default artwork. Each Recycle Bin state has its own preview and reset button. Save to apply your changes or press Escape to discard them.

## Docklet mouse gestures

For docklets that support it, hold the left button over a stationary icon for 550 ms to trigger its hold action. Moving away cancels the timer. A double-click delivers the first click and then the double-click event. Docklets without either callback continue to receive ordinary clicks.

## Save a dock image

Right-click the panel and choose **Save dock screenshot…** to export a transparent PNG at the current display scale. The image includes the dock and its icons. Live window thumbnails use application icons in the exported file.

## Add a translation

Copy `docs/languages/uk.lang` to a new UTF-8 file in the same directory. Use a two-letter language code such as `de.lang` or a regional name such as `pt-BR.lang`. Each line maps an English label to a translation, separated by the first equals sign. Keep the English key, format placeholders and file extensions intact. Lines starting with # are comments. Missing entries use English. Open General, select the language and save. The app picker reads the same file. In Auto mode, Windows selects the two-letter language when available.