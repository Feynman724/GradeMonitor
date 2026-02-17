using System.Net;
using System.Net.Http;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GradeMonitor.Models;

namespace GradeMonitor.Services;

/// <summary>
/// 本科生教务网服务
/// 负责登录教务网和获取成绩数据
/// </summary>
public class ZdbkService
    : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly CookieContainer _cookieContainer;
    private Cookie? _jSessionId;
    private Cookie? _route;
    private DateTime _lastUpdateTime = DateTime.MinValue;

    public ZdbkService()
    {
        _cookieContainer = new CookieContainer();
        var handler = new HttpClientHandler
        {
            CookieContainer = _cookieContainer,
            AllowAutoRedirect = false
        };
        _httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(8)
        };
        _httpClient.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/110.0.0.0 Safari/537.36");
    }

    /// <summary>
    /// 使用统一身份认证的 Cookie 登录教务网
    /// </summary>
    public async Task LoginAsync(Cookie ssoCookie)
    {
        try
        {
            // 访问教务网的 SSO 登录入口
            var ssoLoginUrl = "https://zjuam.zju.edu.cn/cas/login?service=" +
                             Uri.EscapeDataString("https://zdbk.zju.edu.cn/jwglxt/xtgl/login_ssologin.html");

            _cookieContainer.Add(new Uri("https://zjuam.zju.edu.cn"), ssoCookie);

            var response = await _httpClient.GetAsync(ssoLoginUrl);
            var responseBaseUri = response.RequestMessage?.RequestUri;

            // 检查响应状态
            if (!response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.Redirect)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                throw new Exception($"SSO 登录请求失败：{response.StatusCode}。响应内容：{responseBody.Substring(0, Math.Min(200, responseBody.Length))}");
            }

            // 获取重定向地址
            Uri? locationUri = response.Headers.Location;
            if (locationUri == null)
            {
                // 如果没有 Location 头，检查响应内容中是否有重定向
                var responseBody = await response.Content.ReadAsStringAsync();
                var locationMatch = System.Text.RegularExpressions.Regex.Match(responseBody, @"window\.location\s*=\s*[""']([^""']+)[""']");
                if (locationMatch.Success)
                {
                    var rawLocation = locationMatch.Groups[1].Value;
                    locationUri = Uri.TryCreate(rawLocation, UriKind.Absolute, out var abs)
                        ? abs
                        : (responseBaseUri != null ? new Uri(responseBaseUri, rawLocation) : new Uri(rawLocation, UriKind.RelativeOrAbsolute));
                }
                else
                {
                    throw new Exception($"SSO Cookie 无效或已过期。响应状态：{response.StatusCode}，响应内容：{responseBody.Substring(0, Math.Min(200, responseBody.Length))}");
                }
            }

            if (locationUri != null && responseBaseUri != null && !locationUri.IsAbsoluteUri)
            {
                locationUri = new Uri(responseBaseUri, locationUri);
            }

            var location = locationUri?.ToString();
            if (string.IsNullOrWhiteSpace(location))
            {
                throw new Exception("无法获取教务网重定向地址（Location 为空）");
            }

            // 如果地址是 http，改为 https
            if (location.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                location = "https://" + location.Substring("http://".Length);
            }

            // 访问重定向地址，获取教务网 Cookie
            response = await _httpClient.GetAsync(location);

            // 从响应头中提取 Set-Cookie，因为 CookieContainer 可能没有正确设置路径
            var setCookieHeaders = new List<string>();
            if (response.Headers.TryGetValues("Set-Cookie", out var setCookieValues))
            {
                setCookieHeaders.AddRange(setCookieValues);
            }
            
            // 提取 JSESSIONID Cookie（路径必须是 /jwglxt）
            foreach (var setCookieHeader in setCookieHeaders)
            {
                var cookieParts = setCookieHeader.Split(';');
                var nameValue = cookieParts[0].Trim().Split('=');
                if (nameValue.Length == 2)
                {
                    var cookieName = nameValue[0].Trim();
                    var cookieValue = nameValue[1].Trim();
                    
                    // 检查路径
                    var path = cookieParts.FirstOrDefault(p => p.Trim().StartsWith("Path=", StringComparison.OrdinalIgnoreCase));
                    
                    if (cookieName == "JSESSIONID" && (path == null || path.Contains("/jwglxt")))
                    {
                        _jSessionId = new Cookie("JSESSIONID", cookieValue, "/jwglxt", "zdbk.zju.edu.cn");
                        _cookieContainer.Add(new Uri("https://zdbk.zju.edu.cn"), _jSessionId);
                    }
                    else if (cookieName == "route")
                    {
                        _route = new Cookie("route", cookieValue, "/", "zdbk.zju.edu.cn");
                        _cookieContainer.Add(new Uri("https://zdbk.zju.edu.cn"), _route);
                    }
                }
            }

            // 如果还是没有找到，尝试从 CookieContainer 中查找
            if (_jSessionId == null || _route == null)
            {
                var cookies = _cookieContainer.GetCookies(new Uri("https://zdbk.zju.edu.cn"));
                
                // 查找 JSESSIONID（检查路径）
                foreach (Cookie cookie in cookies)
                {
                    if (cookie.Name == "JSESSIONID" && (cookie.Path == "/jwglxt" || cookie.Path == "/"))
                    {
                        _jSessionId = cookie;
                    }
                    else if (cookie.Name == "route" && _route == null)
                    {
                        _route = cookie;
                    }
                }
            }

            if (_jSessionId == null || _route == null)
            {
                // 列出所有可用的 Cookie 以便调试
                var allCookies = _cookieContainer.GetCookies(new Uri("https://zdbk.zju.edu.cn"));
                var cookieList = string.Join(", ", allCookies.Cast<Cookie>().Select(c => $"{c.Name}={c.Value.Substring(0, Math.Min(20, c.Value.Length))}... (Path: {c.Path})"));
                var setCookieInfo = string.Join("; ", setCookieHeaders);
                throw new Exception($"无法获取教务网 Cookie（JSESSIONID 或 route）。\n可用 Cookie：{cookieList}\nSet-Cookie 头：{setCookieInfo}\n响应状态：{response.StatusCode}");
            }

            _lastUpdateTime = DateTime.Now;
        }
        catch (HttpRequestException ex)
        {
            throw new Exception($"网络请求失败：{ex.Message}。请检查网络连接。", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new Exception($"请求超时：{ex.Message}。请检查网络连接或稍后重试。", ex);
        }
    }

    /// <summary>
    /// 检查 Cookie 是否过期（15分钟）
    /// </summary>
    public bool IsCookieExpired()
    {
        return DateTime.Now.Subtract(_lastUpdateTime).TotalMinutes > 15;
    }

    /// <summary>
    /// 获取成绩列表
    /// </summary>
    public async Task<List<Grade>> GetTranscriptAsync()
    {
        if (_jSessionId == null || _route == null)
        {
            throw new Exception("未登录教务网");
        }

        // 发送 POST 请求获取成绩
        var url = "https://zdbk.zju.edu.cn/jwglxt/cxdy/xscjcx_cxXscjIndex.html" +
                  "?doType=query&queryModel.showCount=5000";

        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Cookie", $"{_jSessionId.Name}={_jSessionId.Value}; {_route.Name}={_route.Value}");

        var response = await _httpClient.SendAsync(request);
        var responseText = await response.Content.ReadAsStringAsync();

        // 使用正则表达式提取 JSON 数据
        var match = Regex.Match(responseText, @"(?<=""items"":)\[(.*?)\](?=,""limit"")", RegexOptions.Singleline);
        if (!match.Success)
        {
            throw new Exception("无法解析成绩数据");
        }

        var transcriptJson = match.Value;

        // 解析 JSON
        var grades = JsonSerializer.Deserialize<List<Grade>>(transcriptJson, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new List<Grade>();

        // 过滤掉无效数据
        return grades.Where(g => !string.IsNullOrEmpty(g.CourseId)).ToList();
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
