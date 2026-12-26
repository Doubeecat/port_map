using System;
using System.Windows;
using PortMapper.Core;

namespace PortMapper.UI
{
    internal static class Strings
    {
        public static bool Chinese { get; private set; }

        public static string Get(string key) { return (string)Application.Current.Resources[key]; }

        public static string Explain(Exception ex)
        {
            var problem = ex as RuleException;
            if (problem == null) return ex.Message;
            return (Get(problem.Code) + " " + problem.Message).Trim();
        }

        private static void Add(string key, string zh, string en)
        {
            Application.Current.Resources[key] = Chinese ? zh : en;
        }

        public static void Use(bool chinese)
        {
            Chinese = chinese;
            Add("Language", "EN", "中文");
            Add("Administrator", "管理员", "Administrator");
            Add("ReadOnly", "只读模式", "Read only");
            Add("Elevate", "以管理员身份重启", "Restart as admin");
            Add("NeedAdmin", "修改规则需要管理员权限。是否重启并保留当前输入？重启后请再次确认操作。", "Restart as administrator? Your draft will be restored. Confirm the action after restarting.");
            Add("Mappings", "映射规则", "Mappings");
            Add("New", "新建映射", "New mapping");
            Add("Search", "搜索地址或端口", "Search IP or port");
            Add("Refresh", "刷新", "Refresh");
            Add("Local", "本地监听", "Local listener");
            Add("Target", "转发目标", "Forward to");
            Add("Scope", "访问范围", "Scope");
            Add("Only", "仅本机", "Local only");
            Add("All", "所有网卡", "All interfaces");
            Add("Specific", "指定地址", "Specific IP");
            Add("Actions", "操作", "Actions");
            Add("Edit", "编辑", "Edit");
            Add("Delete", "删除", "Delete");
            Add("ConfirmDelete", "确定删除这条映射？", "Remove this mapping?");
            Add("Copy", "复制命令", "Copy command");
            Add("Copied", "已复制 SSH 命令", "SSH command copied");
            Add("Reading", "正在读取规则…", "Reading rules…");
            Add("Writing", "正在保存更改…", "Applying changes…");
            Add("Loaded", "已同步", "Refreshed");
            Add("Created", "已创建", "Created");
            Add("Updated", "已更新", "Updated");
            Add("Deleted", "已删除", "Deleted");
            Add("Activity", "操作日志", "Activity log");
            Add("NoResults", "没有匹配的映射", "No matching mappings");
            Add("Empty", "还没有映射规则", "No mappings yet");
            Add("EmptyTip", "点击「新建映射」，将本机端口转发到目标服务。", "Choose New mapping to forward a local port to a service.");
            Add("Failed", "读取失败，请刷新重试", "Read failed. Refresh to retry.");
            Add("Choose", "选择一条映射以查看命令", "Select a mapping to view its command");
            Add("EditMapping", "编辑映射", "Edit mapping");
            Add("ListenPort", "本地端口", "Local port");
            Add("RemotePort", "目标端口", "Target port");
            Add("TargetAddress", "目标 IPv4 地址", "Target IPv4 address");
            Add("PasteTip", "可直接粘贴地址和端口，例如 192.168.1.100:22", "Paste an endpoint, such as 192.168.1.100:22");
            Add("Create", "创建映射", "Create");
            Add("Save", "保存更改", "Save changes");
            Add("Cancel", "取消", "Cancel");
            Add("Warning", "所有网卡均会监听此端口，其他设备可能访问目标服务。", "Other devices may reach this service through any network interface.");
            Add("ConfirmAll", "确认监听所有网卡？", "Listen on all interfaces?");
            Add("Persistence", "关闭程序后，Windows 仍会保留这条映射。", "Windows keeps this rule after the app closes.");
            Add("Unsupported", "仅支持数字 IPv4 监听地址。", "Only numeric IPv4 listeners are supported.");
            Add("LocalPortInvalid", "本地端口必须为 1 至 65535 的整数。", "Local port must be 1–65535.");
            Add("RemotePortInvalid", "目标端口必须为 1 至 65535 的整数。", "Target port must be 1–65535.");
            Add("HostInvalid", "请输入有效的目标 IPv4 地址。", "Enter a valid IPv4 address.");
            Add("Loop", "目标不能指回同一个监听端口。", "The target cannot be the same listener.");
            Add("Conflict", "与现有规则冲突，请更换端口或编辑原规则。", "Change the port or edit the conflicting rule.");
            Add("PortBusy", "本地端口不可用，请更换端口。", "Local port unavailable. Choose another port.");
            Add("Stale", "此规则已被外部修改，请重新选择。", "This rule has changed. Select it again.");
            Add("ParseFailed", "无法识别系统规则。", "Unexpected netsh output.");
            Add("Timeout", "系统命令超时，请刷新重试。", "Command timed out. Refresh and retry.");
            Add("NetshFailed", "系统命令失败。", "System command failed.");
            Add("NotVerified", "未能确认更改，请检查系统规则。", "Change could not be verified. Check the rules.");
        }
    }
}
