# LockCat

![LockCat](src/LockCat/Assets/Pixel/target-logo.png)

[English](README.md) · **简体中文** · [日本語](README.ja.md)　|　[下载安装包](https://github.com/Throb7777/LockCat/releases) · [反馈问题](https://github.com/Throb7777/LockCat/issues/new/choose)

你好，我是 LockCat，一只住在 Windows 桌面上的像素小猫。猫咪踩上键盘时，按一下快捷键就能暂时拦住本机按键。需要远程使用电脑时，还可以顺手关闭显示器，让电脑继续运行。

**锁定用 `Ctrl + Alt + K`，恢复用 `Ctrl + Alt + P`。** 锁定后也能用鼠标单击桌面小猫恢复。LockCat 保留鼠标操作，不会锁定 Windows 账户。离开电脑时如需登录保护，请使用 `Win + L`。

![LockCat 主设置窗口，包含快捷键、锁定行为、小猫外观和个性化选项](docs/images/zh-CN/settings.png)

## 安装与首次使用

1. 在 Windows 10 或更新版本的 x64 电脑上，从 [Releases](https://github.com/Throb7777/LockCat/releases) 下载 `LockCatInstaller.exe`。升级前先从系统托盘退出旧版。
2. 运行安装器，选择安装位置和是否开机自启动。选择 `D:\Apps` 时会安装到 `D:\Apps\LockCat`。直接选已有的 `LockCat` 文件夹也可以。
3. 右键小猫或托盘图标，打开「设置」。点「试按恢复键」，在 10 秒内按下已保存的恢复组合键，确认软件能识别后再尝试锁定。

点击键帽即可修改快捷键。锁定键与恢复键必须不同，每组包含至少一个修饰键和一个主键，最多三个键。如果新组合已被占用，原先可用的快捷键会保留。

## 桌面小猫

| 想做什么 | 操作 |
| --- | --- |
| 锁定键盘 | 按锁定快捷键、右键选择锁定，或快速连续点击小猫三次。前两次三连击会弹出确认框，取消也计入次数。 |
| 恢复键盘 | 按恢复快捷键、单击已锁定的小猫，或在托盘菜单中选择「恢复」。 |
| 移动小猫 | 按住鼠标左键拖动，松开后记住位置。 |
| 找回小猫 | 在托盘菜单中选择「找回小猫」，将它带回主屏幕。 |
| 暂停动画 | 右键选择「暂停动画」。三连击、右键锁定和单击恢复仍然有效。 |

## 装扮与实时预览

![橘猫、黑猫和奶牛猫](docs/images/cats.png)

从小猫右键菜单或「设置 → 小猫外观」打开「装扮小猫」。选择毛色、切换大小或拖动透明度滑杆时，**窗台和桌面上的小猫会一起变化**。可以对着自己的壁纸或工作窗口试到满意为止。原本隐藏的小猫会暂时出现，退出装扮窗口后恢复之前的显示选择。

![装扮小猫，橘猫、标准尺寸、90% 透明度](docs/images/zh-CN/customize.png)

- **完成**将当前外观带回主设置，桌面继续预览。再点**保存更改**，下次启动才会使用新外观。
- 在装扮窗口点**取消**、按 `Esc` 或关闭窗口，回到本次打开前的效果。在主设置中取消或关闭，放弃整次尚未保存的修改。
- **恢复默认**也可以先预览。安静模式会减少随机动作、气泡和特效，适合专心工作时使用。
- 主设置里的显示、置顶、主题和语言可以先试再保存。支持简体中文、英语、日语以及浅色、深色、跟随系统三种主题选项。

<details>
<summary>查看深色主题</summary>

![深色主题设置窗口](docs/images/zh-CN/dark.png)

</details>

## 锁定与显示器

托盘的「临时操作」提供仅锁键盘、锁定并关屏、仅关屏三种选择，不会改动默认设置。要改变日常行为，在「锁定行为」中切换「锁定时关闭屏幕」。

打开「高级」可重新检测显示器。自动模式优先使用 DDC/CI 电源控制。只要有一台显示器不支持，程序就会通过 Windows 统一关屏。也可以直接选择「Windows 兼容关屏」。点「完成」后回到主设置保存。

![显示器设置示例，两台显示器中有一台需要 Windows 兼容模式](docs/images/zh-CN/display.png)

## 常见问题

**忘了恢复快捷键怎么办？**

用鼠标单击桌面小猫，或从托盘选择「恢复」。恢复后可以打开设置查看或修改快捷键。

**关屏后电脑会休眠吗？**

LockCat 只发送关屏指令。后台任务可以继续运行，Windows 自身的睡眠计划仍然有效。显示器表现异常时，可改用 Windows 兼容模式。

**还能远程操作吗？**

程序会尽量放行 Windows 标记为远程会话或注入的按键。不同远控工具传递输入的方式不同，请先在能操作本机时测试恢复方式。

**怎样卸载并保留偏好？**

从开始菜单运行卸载程序，或打开安装目录中的 `LockCatUninstaller.exe`。选择保留设置后，重新安装可以继续使用之前的偏好。

## 隐私

日常使用无需账号或网络。LockCat 在本机处理键盘事件，用于识别快捷键、拦截按键和触发小猫的打字反应，不保存输入的文本。设置通常存放在 `%APPDATA%\LockCat\settings.json`。

## 从源码构建

在 Windows 上安装 .NET 8 SDK，从仓库根目录运行以下 PowerShell 命令。

```powershell
dotnet build src\LockCat\LockCat.csproj -c Release
dotnet build src\LockCat.Installer\LockCat.Installer.csproj -c Release
dotnet build src\LockCat.Uninstaller\LockCat.Uninstaller.csproj -c Release
dotnet run --project qa-uninstall-safety\LockCatUninstallSafetyProbe.csproj -c Release
powershell -NoProfile -File .\qa-lock-behavior\run.ps1
```

界面回归需要可用的 Windows 桌面和空闲的 `Ctrl + Alt + F19` 至 `F24` 组合键。测试使用模拟键盘拦截和显示器服务，不会锁住本机键盘或关闭屏幕。

<details>
<summary>打包自包含的 Windows x64 单文件安装器</summary>

```powershell
dotnet publish src\LockCat\LockCat.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist\LockCat
dotnet publish src\LockCat.Uninstaller\LockCat.Uninstaller.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist\LockCat-uninstaller-build
$payload = (Resolve-Path dist\LockCat).Path
$uninstaller = (Resolve-Path dist\LockCat-uninstaller-build\LockCatUninstaller.exe).Path
dotnet publish src\LockCat.Installer\LockCat.Installer.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true "-p:PayloadSourceDir=$payload" "-p:UninstallerBundlePath=$uninstaller" -o dist\LockCat-installer
```

</details>

## 许可证

采用 [MIT 许可证](LICENSE)。字体及素材来源见 [第三方声明](THIRD_PARTY_NOTICES.md)。
