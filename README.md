# CROSSHAIR

Windows 屏幕中心十字准星小工具，用于单机游戏辅助瞄准。

- 主屏幕正中心显示黑色纤细十字线，背景完全透明
- 鼠标点击穿透、不抢焦点、不占任务栏、不注入游戏进程
- `Ctrl+O` 显示 / 隐藏，托盘图标管理
- 参数可调：臂长、线宽、中心留空、颜色、不透明度

## 使用

直接双击 `CROSSHAIR.exe`，准星出现在主屏幕中心。

- `Ctrl+O`：显示 / 隐藏
- 托盘图标左键：显示 / 隐藏
- 托盘右键菜单：显示或隐藏、重新置顶、重新加载配置、编辑配置文件、退出

安装到系统（可选）：

```powershell
powershell -ExecutionPolicy Bypass -File install.ps1
```

默认复制到 `%LOCALAPPDATA%\Programs\CROSSHAIR`，并创建桌面与开始菜单快捷方式。
加 `-Autostart` 可设置开机自启；运行 `uninstall.ps1` 卸载。

## 配置

`config.ini` 与 exe 同目录，修改后可在托盘菜单点「重新加载配置」。

| 键 | 说明 | 默认 |
| --- | --- | --- |
| arm | 单臂长度（像素） | 30 |
| gap | 中心留空半径（像素），0 为实心 | 4 |
| thickness | 线宽（像素） | 1 |
| red / green / blue | 颜色 | 0 / 0 / 0 |
| alpha | 不透明度 0~255 | 255 |

## 构建

需要 Windows 自带的 .NET Framework 4.8（无需安装额外 SDK）：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

输出 `dist\CROSSHAIR.exe`，单文件，约 17 KB。

## 限制

- 独占全屏（Exclusive Fullscreen）无法覆盖，请把游戏改为「无边框窗口 / 全屏窗口」。
- 程序为纯外部置顶透明窗口，不做周期性置顶刷新，避免干扰游戏画面合成。
