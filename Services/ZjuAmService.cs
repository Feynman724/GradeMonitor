using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Numerics;

namespace GradeMonitor.Services;

/// <summary>
/// 浙大统一身份认证服务
/// 实现 CAS (Central Authentication Service) 登录
/// </summary>
public class ZjuAmService
    : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly CookieContainer _cookieContainer;

    public ZjuAmService()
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
    /// 获取统一身份认证的 Cookie
    /// </summary>
    /// <param name="username">学号</param>
    /// <param name="password">密码</param>
    /// <returns>iPlanetDirectoryPro Cookie</returns>
    public async Task<Cookie> GetSsoCookieAsync(string username, string password)
    {
        // 步骤 1: 获取登录页面，提取 execution 参数
        var loginUrl = "https://zjuam.zju.edu.cn/cas/login";
        var response = await _httpClient.GetAsync(loginUrl);
        var body = await response.Content.ReadAsStringAsync();

        // 从 HTML 中提取 execution 参数
        var executionMatch = Regex.Match(body, @"name=""execution"" value=""(.*?)""");
        if (!executionMatch.Success)
        {
            throw new Exception("无法获取 execution 参数");
        }
        var execution = executionMatch.Groups[1].Value;

        // 步骤 2: 获取 RSA 公钥
        var pubKeyUrl = "https://zjuam.zju.edu.cn/cas/v2/getPubKey";
        response = await _httpClient.GetAsync(pubKeyUrl);
        body = await response.Content.ReadAsStringAsync();

        // 解析公钥
        var modulusMatch = Regex.Match(body, @"""modulus"":""(.*?)""");
        var exponentMatch = Regex.Match(body, @"""exponent"":""(.*?)""");

        if (!modulusMatch.Success || !exponentMatch.Success)
        {
            throw new Exception("无法获取 RSA 公钥");
        }

        var modulusStr = modulusMatch.Groups[1].Value;
        var exponentStr = exponentMatch.Groups[1].Value;

        // 步骤 3: 使用 RSA 公钥加密密码
        var pwdEnc = EncryptPassword(password, modulusStr, exponentStr);

        // 步骤 4: 提交登录请求
        var loginData = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("username", username),
            new KeyValuePair<string, string>("password", pwdEnc),
            new KeyValuePair<string, string>("execution", execution),
            new KeyValuePair<string, string>("_eventId", "submit"),
            new KeyValuePair<string, string>("rememberMe", "true")
        });

        response = await _httpClient.PostAsync(loginUrl, loginData);

        // 检查是否登录成功
        var cookies = _cookieContainer.GetCookies(new Uri("https://zjuam.zju.edu.cn"));
        var ssoCookie = cookies["iPlanetDirectoryPro"];

        if (ssoCookie == null)
        {
            throw new Exception("登录失败：学号或密码错误");
        }

        return ssoCookie;
    }

    /// <summary>
    /// 使用 RSA 公钥加密密码
    /// </summary>
    private string EncryptPassword(string password, string modulusStr, string exponentStr)
    {
        // 将十六进制字符串转为 BigInteger
        var modulus = BigInteger.Parse("0" + modulusStr, System.Globalization.NumberStyles.HexNumber);
        var exponent = BigInteger.Parse("0" + exponentStr, System.Globalization.NumberStyles.HexNumber);

        // 将密码转为字节数组，再转为十六进制字符串，最后转为 BigInteger
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        var passwordHex = string.Join("", passwordBytes.Select(b => b.ToString("x2")));
        var passwordInt = BigInteger.Parse("0" + passwordHex, System.Globalization.NumberStyles.HexNumber);

        // RSA 加密：密文 = 明文^指数 mod 模数
        var encrypted = BigInteger.ModPow(passwordInt, exponent, modulus);

        // 转为十六进制字符串，补齐到 128 位
        var result = encrypted.ToString("x");
        return result.PadLeft(128, '0');
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
