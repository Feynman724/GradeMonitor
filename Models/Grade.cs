using System.Text.Json;
using System.Text.Json.Serialization;

namespace GradeMonitor.Models;

/// <summary>
/// 成绩数据模型
/// </summary>
public class Grade
{
    [JsonPropertyName("xkkh")]
    public string? CourseId { get; set; }  // 课程号

    [JsonPropertyName("kcmc")]
    public string? CourseName { get; set; }  // 课程名

    [JsonPropertyName("cj")]
    public string? Score { get; set; }  // 成绩

    [JsonPropertyName("xf")]
    [JsonConverter(typeof(StringToDoubleConverter))]
    public double Credit { get; set; }  // 学分

    [JsonPropertyName("xn")]
    public string? Year { get; set; }  // 学年

    [JsonPropertyName("xq")]
    public string? Semester { get; set; }  // 学期

    /// <summary>
    /// 判断成绩是否已出
    /// </summary>
    public bool HasScore => !string.IsNullOrEmpty(Score) && Score.Trim() != "";

    public override string ToString()
    {
        return $"{CourseName} - {Score ?? "未出成绩"} ({Credit} 学分)";
    }

    /// <summary>
    /// 用于比较两个成绩是否相同（用于检测更新）
    /// </summary>
    public bool Equals(Grade other)
    {
        if (other == null) return false;
        return CourseId == other.CourseId && Score == other.Score;
    }
}

/// <summary>
/// JSON 转换器：将字符串或数字转换为 double
/// </summary>
public class StringToDoubleConverter : JsonConverter<double>
{
    public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var stringValue = reader.GetString();
            if (double.TryParse(stringValue, out var result))
            {
                return result;
            }
            return 0.0;
        }
        else if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetDouble();
        }
        else if (reader.TokenType == JsonTokenType.Null)
        {
            return 0.0;
        }
        
        throw new JsonException($"无法将 {reader.TokenType} 转换为 double");
    }

    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }
}
