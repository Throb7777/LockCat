# LockCat

![LockCat](src/LockCat/Assets/Pixel/target-logo.png)

**English** · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)　|　[Download](https://github.com/Throb7777/LockCat/releases) · [Report an issue](https://github.com/Throb7777/LockCat/issues/new/choose)

A pixel cat for your Windows desktop. When your real cat settles on the keyboard, use LockCat to block local keystrokes. You can also turn off the displays while the computer keeps running, for example during a remote session.

**Lock with `Ctrl + Alt + K`. Recover with `Ctrl + Alt + P`** or click the desktop cat once. The mouse stays active and your Windows session stays open. Use `Win + L` when you need to secure your account.

![LockCat settings with keyboard shortcuts, lock behavior, cat appearance and startup options](docs/images/en/settings.png)

## Install and try it

1. Download `LockCatInstaller.exe` from [Releases](https://github.com/Throb7777/LockCat/releases) on Windows 10 or later (x64). If you are upgrading, exit the running copy from the system tray first.
2. Choose an install folder and decide whether to start LockCat with Windows. Selecting `D:\Apps` installs to `D:\Apps\LockCat`. You can also select an existing `LockCat` folder.
3. Right-click the cat or the tray icon and open **Settings**. Choose **Test recovery key** and press the saved recovery shortcut within ten seconds. Check that LockCat recognizes it before you lock the keyboard.

Click a keycap to edit a shortcut. Each shortcut needs at least one modifier and one main key, with a maximum of three keys. Use different combinations for lock and recovery. If a new combination is busy, your previous working shortcuts stay active.

## Desktop cat

| Action | How to do it |
| --- | --- |
| Lock | Use the shortcut, right-click and choose **Lock Now**, or triple-click the cat. The first two triple-clicks ask for confirmation, even if you dismiss the first prompt. |
| Recover | Use the recovery shortcut, click the locked cat once, or choose **Recover** in the tray. |
| Move | Drag with the left mouse button. LockCat remembers where you let go. |
| Find the cat | Choose **Bring cat back** in the tray to return the cat to the primary display. |
| Pause animation | Right-click and choose **Pause Animation**. Triple-click, the lock menu and single-click recovery still work. |

## Preview your cat on the desktop

![Ginger, black and tuxedo cats](docs/images/cats.png)

Open **Customize cat** from the cat menu or **Settings → Cat Appearance**. Change the coat or size, or drag the opacity slider. **The cat on your desktop changes along with the windowsill preview**, so you can judge the result against your wallpaper or an open document. A hidden cat appears temporarily while you customize it.

![Ginger cat at standard size and 90% opacity](docs/images/en/customize.png)

- **Done** returns to Settings and keeps the preview. Choose **Save Changes** to keep the new look after a restart.
- **Cancel**, `Esc` or closing the customization window restores the look you had when you opened it. Cancel or close Settings to discard all pending edits.
- **Reset to defaults** lets you try the original look before saving. Turn on **Quiet mode** for fewer spontaneous actions, bubbles and effects.
- Preview visibility, always-on-top, language and theme in Settings. Choose English, Simplified Chinese or Japanese and a light, dark or system theme.

<details>
<summary>See the dark theme</summary>

![Settings in dark mode](docs/images/en/dark.png)

</details>

## Display power

The tray's **Quick actions** let you lock the keyboard, lock and turn off the displays, or just turn off the displays for one session. Use **Lock behavior** in Settings to change the default.

Open **Advanced** to detect your displays again. Automatic mode tries DDC/CI power control first. If any display lacks support, LockCat uses Windows for all displays. You can also select **Windows screen-off** directly. Choose **Done**, then **Save Changes**.

![Example display settings with one DDC/CI display and one using Windows compatibility mode](docs/images/en/display.png)

## Common questions

**I forgot the recovery shortcut. What do I do?**

Click the desktop cat once or choose **Recover** from the tray. Open Settings afterward to check or change the shortcut.

**Does turning off the displays put the computer to sleep?**

LockCat only requests display power-off. Background tasks can continue, and Windows sleep timers still apply. Try Windows screen-off if a display behaves unexpectedly.

**Will remote input still work?**

LockCat tries to pass through input that Windows identifies as remote-session or injected input. Remote tools differ, so test recovery while you still have local access.

**Can I keep my settings when uninstalling?**

Run the uninstaller from the Start menu or open `LockCatUninstaller.exe` in the install folder. Choose to keep settings if you plan to reinstall.

## Privacy

Everyday use requires no account or internet connection. LockCat processes keyboard events locally to recognize shortcuts, block key presses and trigger typing reactions. It does not store the text you type. Settings normally live in `%APPDATA%\LockCat\settings.json`.

## Build from source

Install the .NET 8 SDK on Windows and run these PowerShell commands from the repository root.

```powershell
dotnet build src\LockCat\LockCat.csproj -c Release
dotnet build src\LockCat.Installer\LockCat.Installer.csproj -c Release
dotnet build src\LockCat.Uninstaller\LockCat.Uninstaller.csproj -c Release
dotnet run --project qa-uninstall-safety\LockCatUninstallSafetyProbe.csproj -c Release
powershell -NoProfile -File .\qa-lock-behavior\run.ps1
```

The UI checks need an interactive Windows desktop with `Ctrl + Alt + F19` through `F24` available. They substitute the keyboard hook and monitor service so your keyboard and displays stay active.

<details>
<summary>Package a self-contained Windows x64 installer</summary>

```powershell
dotnet publish src\LockCat\LockCat.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist\LockCat
dotnet publish src\LockCat.Uninstaller\LockCat.Uninstaller.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist\LockCat-uninstaller-build
$payload = (Resolve-Path dist\LockCat).Path
$uninstaller = (Resolve-Path dist\LockCat-uninstaller-build\LockCatUninstaller.exe).Path
dotnet publish src\LockCat.Installer\LockCat.Installer.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true "-p:PayloadSourceDir=$payload" "-p:UninstallerBundlePath=$uninstaller" -o dist\LockCat-installer
```

</details>

## License

[MIT](LICENSE). See [third-party notices](THIRD_PARTY_NOTICES.md) for font and asset credits.
