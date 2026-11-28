# 暖暖陪你游

基于 .NET MAUI 的 Windows 专注计时应用。包含事件选择、自定义专注与休息时长、主题切换和专注历史。

## 构建

需要 .NET 10 SDK 和 .NET MAUI Windows 工作负载。在项目目录运行：

```powershell
dotnet build .\LittleDeliveryFocus.csproj -f net10.0-windows10.0.19041.0
```

## 图片资源

公开仓库不包含从游戏活动中提取的官方图片。若要在本地显示图片，请仅添加你有权使用的 PNG 文件到 `Resources\Images`，并使用项目引用的文件名：`event1.png`–`event5.png`、`complete_1.png`、`complete_2.png`、`rest_1.png` 和 `music.png`。

## 项目结构

- `MainPage.xaml`、`MainPage.xaml.cs`：主页与事件选择
- `FocusPage.xaml`、`FocusPage.xaml.cs`：专注和休息计时
- `HistoryPage.xaml`、`HistoryPage.xaml.cs`：专注历史
