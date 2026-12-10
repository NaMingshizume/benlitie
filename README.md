# 笨利贴 · BenLiTie

贴在 Windows 桌面上的便利贴。可以把待办和灵感拖到另一块屏幕，退出后会保留内容与位置。

**[下载 Windows 安装包](https://github.com/NaMingshizume/benlitie/releases/download/v0.1.0/BenLiTie-Setup.exe)** · [查看 v0.1.0 发布说明](https://github.com/NaMingshizume/benlitie/releases/tag/v0.1.0)

- 五色贴纸，支持跨屏拖拽、置顶和待办勾选。
- 从系统托盘新建贴纸，或一键隐藏和恢复全部贴纸。
- 笔记和窗口位置保存在本机，换屏幕后会把屏幕外的贴纸移回可见区域。

<img src="assets/zhibai-white.png" alt="白色贴纸插图" width="60"> <img src="assets/zhibai-red.png" alt="红色贴纸插图" width="60"> <img src="assets/zhibai-blue.png" alt="蓝色贴纸插图" width="60"> <img src="assets/zhibai-yellow.png" alt="黄色贴纸插图" width="60"> <img src="assets/zhibai-green.png" alt="绿色贴纸插图" width="60">

## 下载与使用

从 [GitHub Releases](https://github.com/NaMingshizume/benlitie/releases/tag/v0.1.0) 下载 `BenLiTie-Setup.exe`。安装后双击桌面的 **笨利贴** 快捷方式，应用会驻留在任务栏右下角的通知区域。安装包未做代码签名，Windows 可能提示发布者未知。

- 托盘图标左键：隐藏或显示全部贴纸
- 托盘图标右键：新建白 / 红 / 黄 / 蓝 / 绿五色贴纸、切换全部置顶、退出
- 托盘菜单“显示知白小图”：统一显示或隐藏五款装饰，并记住选择
- 贴纸顶部拖动：移动到任意显示器
- 鼠标移入贴纸：显示移动区、关闭按钮和“完成”；移开后恢复成干净纸面
- `完成`：勾选简单待办
- `×`：隐藏当前贴纸。右键选择「删除」可移除贴纸。
- 右键贴纸：更换颜色、输入字体大小、调整透明度和置顶方式
- 五种贴纸分别使用参考图中对应的迷你知白线稿：白色坐姿、红色趴卧、黄色睡觉、蓝色读书、绿色与猫团在一起
- 知白以 28% Alpha 直接绘制在输入层，文字可透过图案清晰显示
- 右侧滚动条也只在鼠标移入时显示

数据保存在 `%LOCALAPPDATA%\BenLiTie\notes.json`。显示器布局改变后，超出当前屏幕的贴纸会自动移回可见区域。

## 项目结构

```text
笨利贴/
├─ src/
│  ├─ BenLiTie.cs          # 应用、托盘、贴纸窗口、持久化
│  └─ Installer.cs         # Windows 安装程序
├─ assets/                 # 五种贴纸的插图
├─ scripts/
│  ├─ build.ps1            # 编译 exe
│  └─ install-shortcut.ps1 # 创建桌面快捷方式
├─ dist/                    # 构建后生成程序与安装包
└─ README.md
```

## 构建

需要 64 位 Windows、.NET Framework 4.x 和 PowerShell 7。构建脚本使用 Windows 自带的 .NET Framework C# 编译器。在项目目录运行：

```powershell
pwsh -NoProfile -File .\scripts\build.ps1
```

构建完成后，可直接运行 `dist\BenLiTie.release.exe`，或者打开生成的 `dist\BenLiTie-Setup.exe` 安装。

## 当前限制

“桌面层”当前表示普通窗口层级并主动置后；Windows 原生桌面图标层嵌入、开机启动、快捷键和富文本暂未实现。
