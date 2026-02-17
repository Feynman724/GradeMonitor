using System.Text.Json;
using System.Reflection;
using System.IO;
using GradeMonitor.Models;

namespace GradeMonitor.Utils;

/// <summary>
/// 配置管理工具类
/// </summary>
public static class ConfigHelper
{
    private const string ConfigFileName = "appsettings.json";

    /// <summary>
    /// 获取配置文件路径（优先使用应用程序目录）
    /// </summary>
    private static string GetConfigPath()
    {
        // 尝试多个可能的位置
        var possiblePaths = new[]
        {
            // 1. 应用程序目录（推荐）
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ConfigFileName),
            // 2. 当前工作目录
            Path.Combine(Directory.GetCurrentDirectory(), ConfigFileName),
            // 3. 可执行文件所在目录
            Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "", ConfigFileName),
            // 4. 相对路径（向后兼容）
            ConfigFileName
        };

        // 查找已存在的配置文件
        foreach (var path in possiblePaths)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }

        // 如果都不存在，使用应用程序目录
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ConfigFileName);
    }

    /// <summary>
    /// 加载配置
    /// </summary>
    public static AppConfig LoadConfig()
    {
        var configPath = GetConfigPath();
        
        if (!File.Exists(configPath))
        {
            throw new FileNotFoundException($"配置文件 {configPath} 不存在");
        }

        var json = File.ReadAllText(configPath);
        var config = JsonSerializer.Deserialize<AppConfig>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (config == null)
        {
            throw new Exception("配置文件格式错误");
        }

        return config;
    }

    /// <summary>
    /// 保存配置
    /// </summary>
    public static void SaveConfig(AppConfig config)
    {
        var configPath = GetConfigPath();
        
        // 确保目录存在
        var directory = Path.GetDirectoryName(configPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        var json = JsonSerializer.Serialize(config, options);
        File.WriteAllText(configPath, json);
    }
}
