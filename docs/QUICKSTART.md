# DesktopPet 快速开始指南

## 环境要求

| 项目 | 要求 |
|------|------|
| 操作系统 | Windows 10 / 11 (x64) |
| 运行时 | .NET 8.0 Desktop Runtime（仅从源码编译时需要 SDK） |
| AI API 密钥 | DeepSeek 或其他 OpenAI 兼容 API（可选） |

> 如果使用发布版本（单文件 exe），无需安装 .NET 运行时，应用已自带。

---

## 三步上手

### 第一步：获取应用

**方式 A — 使用发布版本（推荐）**

1. 从 Releases 页面下载最新 `DesktopPet-win-x64.zip`
2. 解压到任意目录（如 `D:\DesktopPet\`）

**方式 B — 从源码编译**

1. 确保已安装 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
2. 在项目根目录双击运行 `publish.bat`
3. 编译产物位于 `publish\` 目录

### 第二步：配置 API 密钥

1. 打开应用目录中的 `appsettings.json`
2. 找到 `AI` 配置段，填入你的 API 密钥：

```json
{
  "AI": {
    "Provider": "DeepSeek",
    "ApiKey": "你的API密钥",
    "BaseUrl": "https://api.deepseek.com",
    "Model": "deepseek-v4-flash",
    "MaxTokens": 1024,
    "Temperature": 0.7
  }
}
```

> 如果暂时没有 API 密钥，可以跳过此步。宠物仍可正常显示和交互，只是 AI 对话功能不可用。

### 第三步：启动应用

双击 `DesktopPet.Application.exe`，Ordis 将出现在屏幕右下角。

---

## 基本操作

| 操作 | 效果 |
|------|------|
| 左键单击宠物 | 触发互动对话 |
| 右键宠物 | 打开菜单（聊天、报告、成就、语音、角色切换） |
| 拖拽宠物 | 移动到桌面任意位置 |
| 双击宠物 | 触发特殊动画 |

启动后等待几分钟，Ordis 会根据你的使用行为主动发起对话。

---

## 语音功能配置（可选）

如需使用语音识别功能：

1. 从 [Whisper.net Models](https://github.com/sandrohanea/whisper.net/releases) 下载模型文件
2. 将模型文件放到应用目录的 `stt-models/whisper/` 下：
   ```
   stt-models/
   └── whisper/
       └── ggml-base.bin    # base 模型（约 142MB）
   ```
3. 在 `appsettings.json` 中确认语音功能已开启：
   ```json
   {
     "Voice": {
       "RecognitionEnabled": true,
       "SynthesisEnabled": true
     }
   }
   ```

---

## 常见问题

### Q: 启动后没有任何反应？

- 检查是否被杀毒软件拦截，将应用目录加入白名单
- 确认系统为 Windows 10 或更高版本
- 查看应用目录下是否有错误日志

### Q: AI 对话不回复？

- 确认 `appsettings.json` 中的 `ApiKey` 已正确填写
- 确认网络连接正常，API 地址可访问
- 检查 API 密钥是否有效或已过期

### Q: 宠物窗口显示异常？

- 右键菜单中切换角色试试
- 尝试调整 `appsettings.json` 中 `Pet.Opacity` 和 `Pet.Size` 的值

### Q: 语音功能无法使用？

- 确认已下载 Whisper 模型文件并放到正确位置
- 确认麦克风设备正常工作
- 检查 `appsettings.json` 中 `Voice.RecognitionEnabled` 是否为 `true`

### Q: 如何开机自启？

在 `appsettings.json` 中设置：
```json
{
  "App": {
    "AutoStart": true
  }
}
```

### Q: 数据存储在哪里？

应用数据（对话历史、成就进度等）存储在应用目录下的 `DesktopPet.db` SQLite 文件中，无需额外配置数据库。

---

## 获取帮助

- 项目主页：[GitHub 仓库](https://github.com/YOUR_USERNAME/DesktopPet)
- 问题反馈：提交 GitHub Issue
