using System.Collections.Generic;

namespace DevAccel.Models;

/// <summary>
/// 加速分组：一个分组对应一整套域名列表。
/// 勾选分组 = 组内全部域名统一进入转发；取消勾选 = 组内全部停止。
/// 不提供组内单个域名的单独开关。
/// </summary>
public class AccelGroup
{
    /// <summary>分组唯一标识</summary>
    public string Id { get; set; } = "";

    /// <summary>分组显示名</summary>
    public string Name { get; set; } = "";

    /// <summary>分组说明（副标题）</summary>
    public string Description { get; set; } = "";

    /// <summary>组内域名列表（精确域名或后缀，如 steamcommunity.com 可匹配 www.steamcommunity.com）</summary>
    public List<string> Domains { get; set; } = new();

    /// <summary>
    /// 转发上游目标（scheme://host[:port]）。
    /// 留空表示按原站直连，仅做本地监听转发，不改写目标。
    /// </summary>
    public string Upstream { get; set; } = "";

    /// <summary>当前是否启用（由界面勾选维护）</summary>
    public bool Enabled { get; set; }
}
