# 倒计时锁定（CountdownLock）

一款浅色苹果风格的 Windows 倒计时锁屏工具。到达设定时间后自动锁定 Windows，计时期间只在屏幕顶部显示置顶的“灵动岛”。

## 功能

- 点击大数字直接输入小时和分钟，默认 20 分钟。
- 15、20、30、40 分钟快捷选项。
- 开始计时后自动隐藏主窗口，在任意程序上方显示倒计时。
- 结束计时、退出程序需要密码。
- 支持修改密码，需验证旧密码并确认新密码。
- 登录 Windows、远程会话解锁时自动启动或唤回主界面。
- 提供桌面和开始菜单快捷方式，以及完整的卸载程序。

## 安装与使用

1. 在 [Releases](https://github.com/hibox200/CountdownLock/releases/latest) 下载 `CountdownLock_Setup_v1.0.0.exe`。
2. 双击安装包，按向导完成安装。安装时需要管理员权限，用于写入程序目录和配置计划任务。
3. 点击大数字的小时或分钟进行输入；按 Enter 确认，按 Esc 放弃修改。
4. 点击“开始计时”，主窗口会隐藏并显示顶部灵动岛。
5. 右击托盘图标可显示界面、设置密码或退出；右击灵动岛可显示界面或结束计时。

**初始密码：`1234`。首次运行后请通过托盘菜单的“设置密码”修改。**

## 系统要求

- Windows 10 或 Windows 11。
- .NET Framework 4.x（Windows 10/11 通常已内置，无需另行安装）。

## 卸载

在 Windows“设置 → 应用 → 安装的应用”中找到“倒计时锁定”，点击卸载。卸载会结束程序、删除计划任务、快捷方式、程序文件和本机密码配置。

## 从源码构建

源码：`CountdownLock.cs`，使用 C# / WinForms，不依赖第三方 NuGet 包。

```powershell
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
  /win32icon:"app.ico" /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll `
  /out:"倒计时锁定.exe" "CountdownLock.cs"
```

安装包工程：`CountdownLock.iss`。安装 Inno Setup 7 后执行：

```powershell
& "ISCC.exe" "CountdownLock.iss"
```

`InstallTasks.ps1` 用于创建登录和会话解锁计划任务，`RemoveTasks.ps1` 用于卸载时清理。
