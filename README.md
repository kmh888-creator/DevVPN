# 开发者加速器 (DevAccelerator)

> 一个精简的 Windows 桌面本地分组网络加速工具，.NET 8 / WPF。

## 与 Watt Toolkit（Steam++）的关系

本项目受 **Watt Toolkit（原名 Steam++，开源仓库 [BeyondDimension/SteamTools](https://github.com/BeyondDimension/SteamTools)）** 启发，借鉴其「按服务分组、整组开启加速」的交互思路，加速域名清单参考其早期版本内置表。

- 本项目与 Watt Toolkit 官方**无隶属、无赞助、无官方授权关系**，不调用其云端服务，不接入任何付费加速接口（含迅游等）。
- **实现差异（非官方复刻）**：Watt Toolkit 现代版本使用其内置本地代理（Titanium-Web-Proxy MITM，配合临时切换系统代理）；本项目当前为自写 `HttpListener` 本地转发监听，**未集成 YARP**。
- Watt Toolkit 的全量加速域名表由云端 `api/Accelerate/All` 下发、不在开源仓库内；本项目内置表来自仓库旧版内置清单，**非云端全量**。
- 纯本地监听在不改 hosts、不切系统代理、不装 VPN 的前提下，应用流量默认不会经过本程序。

## 功能

- **分组模式**：每个分组对应一整套域名列表；勾选分组 = 组内全部域名统一进入转发，取消勾选 = 组内全部停止，不提供组内单个域名开关。
- 顶部「启动加速 / 停止加速」总按钮，默认空闲不监听，点按钮才启动。
- 关闭窗口即最小化到系统托盘后台常驻，单实例运行；勾选状态持久化到 `%APPDATA%\DevAccel\settings.json`。
- 不改 hosts、不切换系统代理、不接入 VPN、不读取或修改浏览器 Cookie / 账号数据、不接入付费接口。
- UI：Windows 10 UWP 简约原生风格。

## 内置分组（15 组）

Steam 社区 / 商店 / 媒体 / 图床 / 聊天、Discord、Twitch 聊天 / 直播、Origin 下载、Ubisoft 更新、Google 人机验证、GitHub 内容 / Gist、Pixiv 全站 / 图床。

## 构建

环境：.NET 8 SDK（net8.0-windows，WPF + WinForms 托盘）。

```bash
dotnet publish DeveloperAccelerator.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

产物为 Windows 独立单 exe（win-x64 自包含）。

## 目录结构

```
DevAccelerator.csproj      工程文件（单文件自包含发布）
app.manifest              asInvoker 清单
App.xaml / App.xaml.cs     单实例、托盘常驻、生命周期
MainWindow.xaml / .cs     UWP 风界面、分组整组勾选、总启动按钮
Models/AccelGroup.cs       分组模型
Services/GroupStore.cs     内置分组表装载 + 勾选状态持久化
Services/ProxyEngine.cs    HttpListener 本地转发守护
Assets/groups.json         内置 15 组域名表（内嵌资源）
```

## 许可与致谢

域名分组思路与部分清单参考自开源项目 Watt Toolkit / Steam++（BeyondDimension/SteamTools），致谢原作者。本仓库源码仅供个人学习研究使用。
