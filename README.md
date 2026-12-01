# PrintFlow 2：PDF / 图片批量打印助手

PrintFlow 2 是面向 Windows 10/11 x64 的桌面程序，可批量预览和打印 PDF、JPG/JPEG、PNG、BMP、TIF/TIFF，并可利用桌面版 Microsoft Office 导入 DOCX、PPTX、XLSX。

![PrintFlow 图标](assets/PrintFlow.png)

## 直接使用

从 [GitHub Releases](https://github.com/Rehoshi/PrintFlow/releases/latest) 获取 Windows x64 版本。首次下载建议选标准安装版（`-Setup.exe`），也可以选标准便携版（`-portable.zip`），解压后双击 `PrintFlow.exe`。这两个版本自带 .NET。

安装版会创建开始菜单入口，可选桌面快捷方式，并支持从 Windows 设置中卸载。

已安装 .NET 10 Desktop Runtime（Windows x64）的电脑可以使用名称以 `-lite.zip` 结尾的轻量版。

如需回退到加入 Office 导入之前的版本，可下载 [2.2.0 标准便携版](https://github.com/Rehoshi/PrintFlow/releases/tag/v2.2.0-legacy)。该版本支持 PDF 和图片，自带 .NET。

导入 Office 文件时，程序调用对应的桌面应用生成临时 PDF，再将内容放入预览和打印队列。Excel 沿用现有打印区域和分页。改动源文件后，请移除旧条目并重新导入。转换失败时可查看该条目的错误信息，或在 Office 中手动导出 PDF。

DOCX 和 XLSX 已通过本机转换测试。PPTX 已接入，但本机 PowerPoint 未能通过自动化打开测试文件，尚未验证通过。

## 主要功能

- 拖放、添加文件或文件夹，调整批量打印顺序。
- 内置 PDF 与图片预览，上/下一页、PDF 页码范围。
- 图片“完整显示”“填满纸张”“按宽度自动分页”三种模式。
- 左、右、上、下边距可分别设置并自动记忆，完整显示模式不会裁掉图片内容。
- 自动、纵向、横向；单面、长边双面、短边双面。
- 彩色、灰度、份数和纸张选择。
- 检测打印机状态及双面/彩色能力；无打印机时预览仍可使用。
- 设置自动记忆、打印进度、取消剩余任务和本地历史日志。单文件失败后继续处理，确认未提交页面的失败项可单独重试。
- PDF 渲染采用直接位图传递，减少打印前的重复编码和解码等待。

## 使用建议

首次在一台新电脑上使用时，先用 1–2 页非敏感文件测试纸张、方向、边距和双面翻页方向。实际无边距能力、纸盒和可打印区域仍由打印机及其驱动决定。

本项目的自动测试不会发送真实打印任务；实体打印机的最终效果需要在目标设备上试打一页确认。

## 从源码构建

在 Windows 上安装 .NET 10 SDK，然后在仓库根目录运行：

```powershell
dotnet build PrintFlow.slnx -c Release
dotnet run --project PrintFlow.App -c Release
```

## 源码结构

- `PrintFlow.App`：Windows 桌面程序。
- `PrintFlow.SmokeTests`：PDF、图片、页码解析和打印机枚举测试。
- `PrintFlow.iss`：标准安装包脚本。

## 许可

PrintFlow 自有代码按 [MIT 许可证](LICENSE) 发布。随包提供的第三方组件沿用各自的许可，见 [第三方许可](third-party/)。
