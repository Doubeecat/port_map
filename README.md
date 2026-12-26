# Port Mapper

轻量的 Windows TCP 端口转发工具。通过 Windows 自带的 `netsh interface portproxy` 管理 IPv4 规则，支持搜索、原地编辑、端口冲突检查和复制 SSH 命令。

[发布版本](https://github.com/Doubeecat/port_map/releases) · [快速上手](docs/QUICKSTART.md) · [连接排查](docs/SSH_DEBUG_GUIDE.md) · [English](#english)

## 开始使用

运行 `dist\PortMapper.exe`。需要 Windows 10/11 和 .NET Framework 4.8。程序为单文件，使用系统提供的 WPF 运行库，无需安装 Python、.NET SDK 或额外的包。

普通权限可以浏览、搜索和复制命令。点击「以管理员身份重启」后可增删改规则。在只读模式下新建时，程序会在重启后恢复填写的内容，等待你再次确认。

![Port Mapper 中文界面，使用演示规则](docs/port-mapper.png)

## 把本地 2222 端口转发到远程 SSH 服务

```text
SSH 客户端  →  127.0.0.1:2222  →  192.168.1.100:22
               Windows 本地监听       目标服务
```

1. 点击「新建映射」，默认范围为「仅本机」，本地端口为 `2222`。
2. 在「目标 IPv4 地址」框粘贴 `192.168.1.100:22`，检查预览中的方向，再点「创建映射」。
3. 选中规则，点击「复制命令」。需要指定用户名时，按下方示例替换 `user`。

```powershell
ssh -p 2222 user@127.0.0.1
```

**访问范围**　仅本机使用 `127.0.0.1`。所有网卡使用 `0.0.0.0`，其他设备可能通过本机的 IPv4 地址访问服务。程序不修改防火墙。规则会在退出程序和重启电脑后保留。

**规则状态**　列表展示系统中已有的 IPv4 到 IPv4 TCP 映射，也包括其他工具创建的规则。修改前会重读并核对选中规则，保存后会检查写入结果。远端服务的可用性需要另行验证。

## 常用操作

| 操作 | 快捷键或入口 |
| --- | --- |
| 根据本地或目标地址、端口搜索 | `Ctrl+F`，在搜索框按 `Esc` 清空 |
| 新建映射 | `Ctrl+N` |
| 重新读取系统规则 | `F5` |
| 编辑目标地址或端口 | 双击规则，或在列表中按 `Enter` |
| 复制 SSH 命令 | 在列表中按 `Ctrl+C` |
| 删除规则 | 点击对应行的删除按钮，或按 `Delete`，核对地址后确认 |
| 查看最近 200 条记录 | 右下角「操作日志」 |

新建或编辑的目标需要是 IPv4 地址，端口范围为 1–65535。编辑时锁定本地监听地址及端口。要更换监听端口，可以先创建新规则、测试连接，然后删除旧规则。

## 构建与测试

在项目目录下打开 PowerShell。脚本使用 .NET Framework 自带的 MSBuild 和 C# 编译器，构建过程无需下载依赖。

```powershell
.\build.bat test
.\build.bat
```

- 测试使用模拟的系统规则及临时回环套接字，在 `build\tests` 内生成界面预览。设置 `$env:PORTMAPPER_READ_TEST = "1"` 后，会额外读取一次本机规则。测试不修改系统映射。
- 构建输出为 `dist\PortMapper.exe`，旧版 `port_map.exe` 和其他文件不会被清理。
- [src/Core](src/Core) 校验地址、解析规则、检查冲突、核验写入结果。
- [src/Windows](src/Windows) 调用 Windows 命令、检查本地端口、处理管理员重启。
- [src/UI](src/UI) 包含 WPF 视图、交互、共享样式和双语文案。
- [tests](tests) 包含转发逻辑和界面测试。

## English

Port Mapper is a single Windows executable built with C# and WPF for .NET Framework 4.8. Run `PortMapper.exe` and use the language switch at the top right. Browsing, searching and copying SSH commands work without administrator privileges.

Choose **New mapping**, keep **Local only** and port `2222`, then paste `192.168.1.100:22` into the target address field. Verify the preview and choose **Create**. Connect with `ssh -p 2222 user@127.0.0.1` using your remote username.

Use **All interfaces** only if other devices should be able to connect. Rules persist after exit and reboot. Press `Ctrl+F` to search, `F5` to refresh, and double-click a row to edit the target. Use the [SSH guide](docs/SSH_DEBUG_GUIDE.md) for connection checks.
