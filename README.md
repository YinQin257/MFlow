# MFlow

Windows x64 桌面分流客户端，支持 TUN 和本机混合代理。通过已有的上游代理转发指定流量，其余连接默认直连。

[下载 Windows 安装包](https://github.com/YinQin257/MFlow/releases/latest) · [查看全部版本](https://github.com/YinQin257/MFlow/releases)

## 5.1 新功能

- 按进程名筛选，点击上传、下载表头按字节数降序或升序排列。
- 启动和每 24 小时查询 GitHub 正式版，发现新版提示前往发布页，不静默执行下载文件。
- TUN 启动时自动关闭指向本机当前上游或 MFlow 的 Windows 手动代理。其他地址先询问。保留地址，不自动重新启用。
- 升级前请在托盘右键退出，运行新版安装程序可原位升级。

## 快速开始

1. 连接上游代理软件，关闭它的 TUN 和 Windows 手动代理，保留本地监听端口。
2. 启动 MFlow，在「上游代理」中设置主机和端口。默认使用 M78 的 127.0.0.1:7890。混合端口通过 SOCKS5 连接，HTTP 仅支持 TCP。
3. 点击「测试连接」并保存应用。测试会访问 chatgpt.com，HTTP 405 表示服务器已响应，不能验证 WebSocket 或实际会话是否可用。
4. 选择「启动 TUN 分流」接管系统连接，或选择「仅本机代理」供应用显式使用 127.0.0.1:17891。启动 TUN 需要管理员权限。请勿同时启用多个 TUN。

安装包自带 Mihomo。仍需自行提供上游代理服务。程序未进行代码签名。

## 分流与监控

- 默认规则见 [rules.yaml](rules.yaml)。Codex 和 OpenAI 相关请求优先按配置走代理，钉钉和微信默认直连。
- 「手动规则」支持进程、精确域名、域名后缀、关键词、IP 和网段。防循环规则优先，其次是手动目标、手动进程和内置规则。同类手动规则重叠时直连优先。新规则影响新连接。
- 右键连接可复制字段、指定出口或断开连接。列表支持筛选、全选和多行复制。显示的出口是本层的转发选择，流量统计不能替代上游账单。
- 「Codex 诊断」对比上游和本地代理建连耗时，并只读查询本机 Codex 近期错误。Codex-CLI.cmd 可为新启动的命令行会话设置代理。

## 数据与退出

配置保存在 %LOCALAPPDATA%\M78Flow。上游配置使用当前 Windows 用户的 DPAPI 加密。启动时内核配置会短暂包含明文凭据。只连接可信代理，避免上传本地运行目录。切换上游会重启内核并断开当前连接。关闭窗口会收至系统托盘并保持分流，双击托盘图标恢复窗口，右键退出才会停止分流。

## 构建

使用 Windows x64、.NET Framework 4.x 的 C# 编译器和 Mihomo Windows amd64 内核。生成安装包另需 Inno Setup 6。可在项目目录执行以下 PowerShell 命令，按本机实际路径替换参数。

```powershell
.\build.ps1 -Core 'C:\Tools\mihomo.exe'
.\build.ps1 -Package -Core 'C:\Tools\mihomo.exe' -Compiler 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
```

程序位于 build，安装包位于 dist。v5.0.0 使用 [Mihomo v1.19.33 源码](https://github.com/MetaCubeX/mihomo/tree/v1.19.33)，内核许可证见 [GPLv3](Mihomo-LICENSE.txt)。安装程序使用 [Inno Setup 中文翻译](https://github.com/jrsoftware/issrc/blob/is-6_3_1/Files/Languages/Unofficial/ChineseSimplified.isl)。

