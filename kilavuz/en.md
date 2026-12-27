# Technoscope Windows Kokpit · Manual {#baslangic}

Windows 10 and 11 · by Kamil Özgen · Technoscope

Opens the Windows settings windows that hide behind menus with one click. The **Repair** tab has tools that fix damaged Windows files and free up space.

- The tabs are on the left. The program opens with the tab you used last.
- The buttons in Sound, Network, Display and System only open Windows' own window; they change no setting themselves.
- The Repair buttons (except the Recycle Bin) first say what they will do and ask.
- The **?** button in the header or **F1** opens this manual at the section of the current tab.

Drag the window edge to enlarge it or maximise it; the cards spread sideways and the size is remembered.

## Installation {#kurulum}

1. Download the latest `Technoscope_Windows_Kokpit_vX.Y.zip` from the **Releases** page on GitHub.
2. Unzip it into a folder and double-click the exe. No installation needed.
3. The program is not code-signed, so Windows may warn about an "unknown publisher": **More info → Run anyway**.

> Stars, your own commands, language and theme are stored in `%AppData%\Technoscope\WindowsToolbox.txt`.

## Favourites {#fav}

Every button has a star in its top right corner. Click it to have the button in this tab too. Click again to remove it.

Your own commands and **Add command** are on this tab too.

## Sound {#ses}

| Button | What it opens |
|---|---|
| Speakers | Sound window, default output device |
| Microphones | Sound window, default recording device |
| Windows sounds | Alert and event sounds |
| Communications | Lowering of other sounds during calls |
| Volume mixer | Volume per program |
| Sound settings, App volume | The sound pages of the modern Settings app |
| Microphone and camera access | Which programs may use them |

## Network & Devices {#ag}

Network adapters, firewall, Bluetooth, Device Manager, mouse and game controllers.

## Display & Language {#ekran}

Display settings, power plan, date and time, region formats, language and keyboard.

## System {#sistem}

Task Manager, Resource Monitor, uninstalling programs, system properties, startup apps, Windows Update, services, Task Scheduler, Event Viewer, Disk Management, system information and DirectX diagnostics.

> Deleting a partition in **Disk Management** erases everything on it. Change nothing there unless you are sure.

## Repair {#onarim}

| When | Button | What runs |
|---|---|---|
| Windows behaves strangely | **Repair Windows** | `DISM /RestoreHealth`, then `sfc /scannow` |
| Just a quick scan | **File scan** | `sfc /scannow` |
| You suspect the disk | **Check the disk** | `chkdsk C: /scan` |
| Some sites do not open | **Refresh internet addresses** | `ipconfig /flushdns` |
| No internet at all, last resort | **Reset the network** | `netsh winsock reset` |
| The sound is gone | **Restart the sound** | Windows audio service |
| The taskbar is frozen | **Refresh the desktop** | Restarts explorer.exe |
| To free up space | **Delete temporary files** | See below |
| To free up space | **Delete update leftovers** | `DISM /StartComponentCleanup` |

- Repairs that need administrator rights run in their own window. The percentage may stay still for a while. The window says **DONE** at the end and closes when you press a key.
- **Do not repair or clean up while broadcasting or recording.** "Restart the sound" cuts the sound of every program.
- **Reset the network** takes effect after a restart. VPN or security software may have to be reinstalled.

### Delete temporary files

- Shows how much can be deleted first, and deletes only if you agree. The files do not go to the Recycle Bin.
- Looks only at the `%LocalAppData%\Temp` folder.
- Files created or changed in the last 24 hours and files in use stay.
- **The Downloads folder, documents, browser history and passwords are not touched.**

## Right-click Menu {#klasor}

Everything about the desktop right-click menu is on this tab. The three buttons at the top open its parts: **Added by me**, **Shown** and **"New" list**. The **preview** on the right shows roughly what the menu looks like and stays in place.

### Added by me

Put the folders, files and programs you open often into the menu.

1. Press **Add folder** or **Add file / program** and choose.
2. Right-click an empty spot on the desktop: your items appear between two lines.

- **Order:** grab a card with the mouse, drag it and drop it on another card.
- **Name:** the pencil gives an item your own name.
- **Icon:** the picture button picks a Windows icon or your own PNG, JPG, ICO or EXE file.
- **Remove:** the bin only removes the item from the menu, nothing is deleted.
- Up to 16 items. The menu works with this program closed.
- On Windows 11 it is under **Show more options**; **Shift + right-click** opens it directly.

## Right-click Menu: Shown {#gizle}

The entries programs added to the desktop menu. Click a card to hide it, click again to bring it back.

- **Shown** entries are at the top, the dimmed **Hidden** ones below.
- The list shows only entries that really have a line in the menu, plus the ones you hid.
- Some programs need **Refresh the desktop** after hiding. They also leave the right-click menu of files.
- No program is removed; entries are hidden for your user only.
- Windows' own lines such as View, Sort by, Refresh and Paste cannot be removed.

## Right-click Menu: "New" list {#yeni}

The types under **New** when you right-click the desktop. The preview shows the **New** submenu.

- **Hide:** click a card; it moves to **Hidden** below. Windows asks for administrator permission for most lines.
- **Add type:** type the extension and optionally pick a template file; new files are copies of it. The bin deletes a type you added.
- **Name:** the pencil gives your own name. Explorer's "Type" column shows it too. Leave it empty for the Windows name.
- **Folder** and **Shortcut** cannot be removed. If the menu does not change at once, press **Refresh the desktop**.

## Your own commands {#kendi}

On the **Favourites** tab press **Add command** and type a name and a command. The command is what you would type in Win + R: a program (`notepad`), a file or folder path, or a web address. The bin removes the command from the list and does not touch the program.

## Language and theme {#ayarlar}

- **Language:** Türkçe, English or Deutsch from the list in the header.
- **Theme:** the ☾ / ☀ button in the header switches between dark and light. The first start follows the Windows theme.

## Running next to the clock {#tepsi}

The three boxes at the bottom of the window:

- **Close button keeps it running next to the clock:** the window hides and a **Kokpit** icon stays next to the clock. Click it to bring the window back; right-click for **Open** and **Exit**. The shortcut brings back the same window.
- **Start with Windows:** the program opens when Windows starts.
- **At Windows start, stay next to the clock:** at Windows start the program opens hidden. Works while **Start with Windows** is ticked.

## Updates {#guncelleme}

At start the program checks the internet once for a new version. Without internet it shows nothing.

- If there is a new version, a yellow link appears in the header: **New version vX.Y available · Update**.
- The program asks first. If you click **Yes** it downloads the new version into the same folder, opens it and deletes the old exe.
- It never installs anything by itself. Your settings are kept.
- **Check for updates** at the top looks whenever you like and tells you the result.
- **Desktop shortcut** on the left puts a shortcut named **Kokpit** on the desktop; after an update it moves to the new version by itself.

## Contact {#iletisim}

Questions and suggestions: the **Contact** link in the program or info@technoscopetv.com. New versions: [github.com/Technoscope-Tv/windows-toolbox](https://github.com/Technoscope-Tv/windows-toolbox). Videos: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
