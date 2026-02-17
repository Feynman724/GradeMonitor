# 浙大成绩监控（Windows / WPF）

这是一个 Windows 桌面程序：定时登录浙大统一身份认证与教务网，拉取成绩列表；当检测到**新成绩/成绩变更**时，自动通过邮件通知。

## 功能

- 自动登录统一身份认证（SSO）
- 获取教务网成绩列表
- 定时轮询检测更新（可配置间隔）
- 发现更新后发送邮件通知
- WPF 现代 UI（含：查看课程 / 手动检查 / 测试邮件）

## 运行环境

- Windows 10/11
- .NET 8 SDK（或更高版本，用于开发/编译）
- .NET Desktop Runtime（运行已发布的程序时需要；通常随 SDK 自带）

## 快速开始（从源码运行）

1. 生成你的本地配置：

- 将 `appsettings.example.json` 复制为 `appsettings.json`
- 填写你的学号、密码、邮箱 SMTP 等信息
- **不要提交/上传 `appsettings.json`**（包含敏感信息）

2. 编译运行（WPF UI）：

```powershell
cd G:\GradeMonitor
dotnet build .\GradeMonitor.Wpf\GradeMonitor.Wpf.csproj
dotnet run --project .\GradeMonitor.Wpf\GradeMonitor.Wpf.csproj
```

> 说明：程序会按以下顺序查找 `appsettings.json`：  
> 1) 程序目录（exe 所在目录） 2) 当前工作目录 3) 可执行文件目录 4) 相对路径

## 发布给普通用户（生成可分发文件）

在项目根目录执行：

```powershell
dotnet publish .\GradeMonitor.Wpf\GradeMonitor.Wpf.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o .\publish
```

把 `publish` 文件夹打包（zip）发给别人即可运行。**用户需要在 `publish` 目录下自行创建 `appsettings.json`**（可参考 `appsettings.example.json`）。

## 安全说明（非常重要）

- **不要上传 `appsettings.json`**：它包含你的学号/密码/邮箱授权码。
- 仓库已提供 `appsettings.example.json` 作为模板。

## 常见问题（FAQ）

- **启动后提示“配置文件 appsettings.json 不存在”**  
  - 确认已在“当前工作目录”或“程序所在目录”放置 `appsettings.json`
  - 可以先复制 `appsettings.example.json` 并改名

- **邮件发送失败/主题乱码**  
  - 确认 SMTP 地址/端口/授权码正确
  - 部分邮箱需要开启 SMTP 或使用“应用专用密码/授权码”

## 项目结构（简要）

- `GradeMonitor.Wpf/`：WPF UI（推荐使用）
- `Forms/` + `Program.cs`：WinForms UI（历史版本/备用）
- `Services/`：登录、抓取成绩、发邮件等核心逻辑
- `Models/`：配置与成绩数据模型
