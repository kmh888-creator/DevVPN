using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using DevAccel.Models;

namespace DevAccel.Services;

/// <summary>
/// 本地反向转发守护进程。
/// 监听 127.0.0.1 的本地端口，按当前启用分组的域名表进行匹配转发。
/// 不修改 hosts、不切换系统代理、不接入 VPN、不读取或改动浏览器 Cookie / 账号数据。
/// </summary>
public class ProxyEngine
{
    private readonly GroupStore _store;
    private HttpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private bool _disposed;

    private static readonly HttpClient _http = new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseProxy = false
    })
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    public bool IsRunning { get; private set; }
    public event Action<string>? Log;
    public event Action? StateChanged;

    // 路由表：精确域名 + 后缀域名
    private readonly HashSet<string> _exact = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _suffix = new();

    public ProxyEngine(GroupStore store) => _store = store;

    /// <summary>根据勾选的分组重建路由表（整组纳入 / 整组移除）</summary>
    public void RefreshRoutes()
    {
        _exact.Clear();
        _suffix.Clear();
        foreach (var g in _store.Groups.Where(x => x.Enabled))
            foreach (var d in g.Domains)
            {
                if (d.StartsWith("*.", StringComparison.Ordinal))
                    _suffix.Add(d[2..]);
                else
                    _exact.Add(d);
            }
        Log?.Invoke($"路由已刷新：启用 {_store.Groups.Count(x => x.Enabled)} 个分组");
    }

    public void Start()
    {
        if (IsRunning) return;
        RefreshRoutes();
        _cts = new CancellationTokenSource();
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://127.0.0.1:{_store.ListenPort}/");
        _listener.Start();
        IsRunning = true;
        StateChanged?.Invoke();
        Log?.Invoke($"本地转发服务已启动，监听 127.0.0.1:{_store.ListenPort}");
        _loop = RunAsync(_cts.Token);
    }

    public void Stop()
    {
        if (!IsRunning) return;
        try { _cts?.Cancel(); _listener?.Stop(); } catch { }
        IsRunning = false;
        StateChanged?.Invoke();
        Log?.Invoke("本地转发服务已停止");
    }

    private async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            HttpListenerContext ctx;
            try
            {
                ctx = await _listener!.GetContextAsync();
            }
            catch (Exception ex)
            {
                if (ct.IsCancellationRequested) break;
                Log?.Invoke($"监听异常：{ex.Message}，3 秒后重试");
                await Task.Delay(3000, ct).ContinueWith(_ => { });
                break;
            }
            _ = HandleAsync(ctx, ct);
        }
    }

    private async Task HandleAsync(HttpListenerContext ctx, CancellationToken ct)
    {
        try
        {
            var host = (ctx.Request.Headers["Host"] ?? ctx.Request.Url?.Host) ?? "";
            host = host.Split(':')[0].Trim().ToLowerInvariant();

            if (!Matches(host))
            {
                ctx.Response.StatusCode = 404;
                ctx.Response.Close();
                return;
            }

            // 命中启用分组：按组配置的上游转发；未配置上游则按原站直连语义处理。
            var upstream = FindUpstream(host);
            var reqUrl = ctx.Request.Url;
            var target = BuildTarget(reqUrl, upstream);

            var req = new HttpRequestMessage(new HttpMethod(ctx.Request.HttpMethod), target);
            foreach (var h in ctx.Request.Headers.AllKeys)
            {
                if (h.Equals("Host", StringComparison.OrdinalIgnoreCase)) continue;
                if (!req.Headers.TryAddWithoutValidation(h, ctx.Request.Headers[h])
                    && req.Content is null)
                    req.Content?.Headers.TryAddWithoutValidation(h, ctx.Request.Headers[h]);
            }

            using var resp = await _http.SendAsync(req, ct);
            ctx.Response.StatusCode = (int)resp.StatusCode;
            foreach (var h in resp.Headers)
                ctx.Response.Headers[h.Key] = string.Join(",", h.Value);

            var body = await resp.Content.ReadAsByteArrayAsync(ct);
            ctx.Response.ContentLength64 = body.Length;
            await ctx.Response.OutputStream.WriteAsync(body, 0, body.Length, ct);
        }
        catch (Exception ex)
        {
            Log?.Invoke($"转发处理失败：{ex.Message}");
            try { ctx.Response.StatusCode = 502; ctx.Response.Close(); } catch { }
        }
        finally
        {
            try { ctx.Response.Close(); } catch { }
        }
    }

    private bool Matches(string host)
    {
        if (_exact.Contains(host)) return true;
        foreach (var s in _suffix)
            if (host == s || host.EndsWith("." + s, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    private string? FindUpstream(string host)
    {
        foreach (var g in _store.Groups.Where(x => x.Enabled))
            foreach (var d in g.Domains)
            {
                var baseD = d.StartsWith("*.") ? d[2..] : d;
                if (host == baseD || host.EndsWith("." + baseD, StringComparison.OrdinalIgnoreCase))
                    return string.IsNullOrWhiteSpace(g.Upstream) ? null : g.Upstream;
            }
        return null;
    }

    private static Uri BuildTarget(Uri? reqUrl, string? upstream)
    {
        if (!string.IsNullOrWhiteSpace(upstream))
        {
            var baseUri = upstream.TrimEnd('/');
            var path = reqUrl?.PathAndQuery ?? "/";
            return new Uri(new Uri(baseUri + "/"), path);
        }
        // 无中继上游：回写原地址，由调用方自行决定接入方式
        return reqUrl ?? new Uri("http://127.0.0.1/");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        try { _listener?.Close(); } catch { }
        _cts?.Dispose();
    }
}
