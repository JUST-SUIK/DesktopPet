# DesktopPet — 领域上下文

## 项目定位

智能桌面宠物监控助手：集电脑使用监控、智能提醒、情绪感知、AI 对话于一体的桌面宠物软件。

## 技术栈

- C# 12 / WPF (.NET 8)
- SQLite
- Claude API / GPT API
- Whisper (本地语音识别)

## 核心领域词汇

| 术语 | 定义 |
|------|------|
| DesktopPet | 桌面宠物应用本身，显示在桌面上的虚拟角色 |
| Monitor | 实时监控模块：应用监控、网站监控、键鼠监控、离开检测 |
| Pet | 桌面宠物角色：像素风格 / 抽象意识体，含待机/互动/情绪动画 |
| Smart Reminder | 智能提醒：娱乐超时提醒、离开提醒 |
| Emotion Sensing | 情绪感知：行为模式分析、键鼠行为分析、时间上下文 |
| Daily Report | 日报总结：使用统计、效率分析、AI 总结 |
| AI Chat | AI 对话：日常聊天、任务管理、数据查询 |

## 架构分层

- DesktopPet.Core — 核心领域层
- DesktopPet.Application — 应用服务层 / UI
- DesktopPet.Modules — 功能模块（Monitor, Pet, AI, Game, Skin, Achievement）
- DesktopPet.Shared — 共享工具层
