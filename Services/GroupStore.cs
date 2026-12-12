using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using DevAccel.Models;

namespace DevAccel.Services;

/// <summary>
/// 分组与域名列表的装载与勾选状态持久化。
/// 内置分组表来自程序内嵌资源；用户可在 %APPDATA%\DevAccel\groups.json 追加自定义分组。
/// </summary>
public class GroupStore
{
    public List<AccelGroup> Groups { get; } = new();
    public int ListenPort { get; private set; } = 26501;

    private static string AppDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DevAccel");

    private static string SettingsPath => Path.Combine(AppDir, "settings.json");

    public void Load()
    {
        var asm = Assembly.GetExecutingAssembly();
        var resName = asm.GetManifestResourceNames()
            .FirstOrDefault(x => x.EndsWith("groups.json", StringComparison.Ordinal))
            ?? throw new FileNotFoundException("内嵌分组资源 groups.json 缺失");

        using (var stream = asm.GetManifestResourceStream(resName)!)
        using (var doc = JsonDocument.Parse(stream))
        {
            var root = doc.RootElement;
            if (root.TryGetProperty("port", out var p) && p.ValueKind == JsonValueKind.Number && p.GetInt32() is int port && port > 0)
                ListenPort = port;

            if (root.TryGetProperty("groups", out var g) && g.ValueKind == JsonValueKind.Array)
                foreach (var e in g.EnumerateArray())
                    Groups.Add(ParseGroup(e));
        }

        // 用户自定义分组（可选合并，同 id 补全域名）
        var userFile = Path.Combine(AppDir, "groups.json");
        if (File.Exists(userFile))
        {
            try
            {
                using var u = JsonDocument.Parse(File.ReadAllText(userFile));
                if (u.RootElement.TryGetProperty("groups", out var ug) && ug.ValueKind == JsonValueKind.Array)
                    foreach (var e in ug.EnumerateArray())
                    {
                        var grp = ParseGroup(e);
                        var exist = Groups.FirstOrDefault(x => x.Id == grp.Id);
                        if (exist == null) Groups.Add(grp);
                        else
                        {
                            foreach (var d in grp.Domains)
                                if (!exist.Domains.Contains(d)) exist.Domains.Add(d);
                        }
                    }
            }
            catch { /* 用户文件损坏则忽略，沿用内置表 */ }
        }

        LoadState();
    }

    private static AccelGroup ParseGroup(JsonElement e)
    {
        var g = new AccelGroup
        {
            Id = e.TryGetProperty("id", out var id) ? id.GetString() ?? "" : "",
            Name = e.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "",
            Description = e.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "",
            Upstream = e.TryGetProperty("upstream", out var u) ? u.GetString() ?? "" : ""
        };
        if (e.TryGetProperty("domains", out var dom) && dom.ValueKind == JsonValueKind.Array)
            foreach (var x in dom.EnumerateArray())
            {
                var s = x.GetString();
                if (!string.IsNullOrWhiteSpace(s)) g.Domains.Add(s.Trim().ToLowerInvariant());
            }
        return g;
    }

    /// <summary>读取上次勾选状态</summary>
    private void LoadState()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            using var doc = JsonDocument.Parse(File.ReadAllText(SettingsPath));
            if (doc.RootElement.TryGetProperty("enabled", out var en) && en.ValueKind == JsonValueKind.Object)
                foreach (var prop in en.EnumerateObject())
                {
                    var grp = Groups.FirstOrDefault(x => x.Id == prop.Name);
                    if (grp != null) grp.Enabled = prop.Value.GetBoolean();
                }
        }
        catch { }
    }

    /// <summary>保存勾选状态</summary>
    public void SaveState()
    {
        try
        {
            Directory.CreateDirectory(AppDir);
            var dict = Groups.ToDictionary(x => x.Id, x => x.Enabled);
            var json = JsonSerializer.Serialize(new { enabled = dict }, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
        }
        catch { }
    }
}
