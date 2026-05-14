# DesktopPet Image Generator MCP Server

为 DesktopPet 桌面宠物项目生成精灵图资源的 MCP (Model Context Protocol) 服务。

## 功能特性

- 🎨 生成角色精灵图（支持 2 个角色：小可爱猫娘、傲娇兔）
- 🎭 支持 10 种情绪状态（idle, happy, sad, angry, surprised, thinking, sleeping, focused, tired, bored）
- 🎬 支持 5 种动画帧序列（idle, wave, jump, dragged, sleep）
- ✨ 生成特效元素（bubble, heart, sweat, anger, star, zzz）
- 📦 支持批量生成角色全套资源
- 💾 支持保存为 PNG 文件（自动缩放到目标尺寸）

## 图像生成后端（三选一，自动降级）

优先级：**SD WebUI 本地 > OpenAI 兼容 API > 模拟模式**

| 后端 | 环境变量 | 说明 |
|------|-----------|------|
| **SD WebUI（推荐）** | `SD_WEBUI_URL` | 本地部署 Stable Diffusion，免费，需 GPU |
| **OpenAI 兼容 API** | `IMAGE_GEN_API_KEY` | DALL-E 或兼容服务，需付费 Key |
| **模拟模式** | 无 | 返回占位图+提示词，用于测试流程 |

## 安装

```bash
cd E:/DesktopPet_Project/DesktopPet/mcp-servers/desktopt-pet-image-generator
npm install
npm install sharp  # 可选，用于自动缩放图像
```

## 配置

### 环境变量说明

| 变量名 | 必填 | 说明 |
|--------|------|------|
| `SD_WEBUI_URL` | 否 | SD WebUI 地址，如 `http://127.0.0.1:7860`，设置后优先使用 |
| `MIMO_API_KEY` | 否 | 小米 MiMo API Key，用于提示词优化 |
| `MIMO_API_BASE` | 否 | MiMo API 地址，默认 `https://token-plan-cn.xiaomimimo.com/v1` |
| `IMAGE_GEN_API_KEY` | 否 | OpenAI 或兼容 API Key（降级备用） |
| `IMAGE_GEN_API_BASE` | 否 | API 基础地址，默认 `https://api.openai.com/v1` |

### WorkBuddy 配置

编辑 `~/.workbuddy/mcp.json`：

```json
{
  "mcpServers": {
    "desktopt-pet-image-generator": {
      "command": "node",
      "args": ["E:\\DesktopPet_Project\\DesktopPet\\mcp-servers\\desktopt-pet-image-generator\\server.js"],
      "env": {
        "SD_WEBUI_URL": "http://127.0.0.1:7860",
        "MIMO_API_KEY": "your-mimo-key-here",
        "MIMO_API_BASE": "https://token-plan-cn.xiaomimimo.com/v1"
      }
    }
  }
}
```

### SD WebUI 本地部署要点

1. 下载 [秋叶 SD WebUI 整合包](https://www.bilibili.com/video/BV1iM4y1y7BW/)
2. 启动 WebUI 时加上 `--api` 参数（开启 API 模式）
3. 默认地址：`http://127.0.0.1:7860`
4. RTX 3050 4GB 推荐：SD 1.5 模型，512x512，20 步，约 15-25 秒/张

## 工具说明

### 1. `generate_sprite` - 生成单个精灵图

| 参数 | 类型 | 说明 |
|------|------|------|
| `character` | enum | **必填**，角色：`cute_cat` / `tsundere_bunny` |
| `emotion` | enum | 情绪状态（与 animation 二选一） |
| `animation` | enum | 动画类型（与 emotion 二选一） |
| `frameIndex` | number | 动画帧编号 0-3 |
| `style` | enum | `pixel` / `cartoon` / `anime`，默认 `pixel` |
| `useMimo` | boolean | 是否用 MiMo 优化提示词，默认 `true` |
| `savePath` | string | 保存文件路径 |

### 2. `generate_character_sprites` - 批量生成全套资源

自动生成：10 情绪图 + 20 动画帧 + 1 头像 = **31 张**

| 参数 | 说明 |
|------|------|
| `character` | 角色名称（必填） |
| `style` | 风格，默认 `pixel` |
| `includeAnimations` | 是否包含动画帧，默认 `true` |
| `includeEffects` | 是否生成特效，默认 `false` |
| `useMimo` | 是否用 MiMo 优化提示词，默认 `true` |
| `saveDir` | 保存目录 |

### 3. `generate_animation_frames` - 生成动画帧序列

| 参数 | 说明 |
|------|------|
| `character` | 角色名称（必填） |
| `animation` | 动画类型（必填） |
| `frameCount` | 帧数，默认 4 |
| `style` | 风格，默认 `pixel` |
| `useMimo` | 是否用 MiMo 优化提示词 |
| `saveDir` | 保存目录 |

### 4. `generate_effect` - 生成特效元素

| 参数 | 说明 |
|------|------|
| `effect` | 特效类型：`bubble`/`heart`/`sweat`/`anger`/`star`/`zzz` |
| `size` | 尺寸，默认 64 |
| `color` | 颜色（十六进制），如 `#FF69B4` |
| `useMimo` | 是否用 MiMo 优化提示词 |
| `savePath` | 保存文件路径 |

### 5. `check_backend_status` - 检查后端状态

无需参数。返回各后端的配置和连接状态，帮助你确认环境是否正确。

## 在 WorkBuddy 中使用

配置完成后**重启 WorkBuddy**，然后直接对话调用：

```
帮我生成小可爱（cute_cat）的开心状态精灵图，
像素风，保存到 E:/DesktopPet/Assets/Characters/CuteCat/happy.png
```

```
生成傲娇兔（tsundere_bunny）的挥手动画 4 帧，
保存到 E:/DesktopPet/Assets/Characters/TsundereBunny/
```

```
检查图像生成后端状态
```

## 输出目录结构

```
Assets/
├── Characters/
│   ├── CuteCat/
│   │   ├── avatar.png
│   │   ├── idle.png, happy.png, ...（10 个情绪状态）
│   │   ├── idle_01.png ~ idle_04.png
│   │   ├── wave_01.png ~ wave_04.png
│   │   └── ...
│   └── TsundereBunny/
│       └── ...
└── Effects/
    ├── bubble.png, heart.png, ...
```

## MiMo 提示词优化

当配置了 `MIMO_API_KEY` 且 `useMimo=true`（默认）时，MCP Server 会：
1. 根据角色/情绪/动画生成基础英文提示词
2. 调用 MiMo API 优化提示词（更详细、更适合 SD）
3. 将优化后的提示词发送给图像生成后端

**MiMo 本身不支持文生图，只负责提示词优化。**

## 性能参考（RTX 3050 4GB）

| 操作 | 耗时 |
|------|------|
| 生成单张 512x512（SD 1.5） | ~15-25 秒 |
| 生成全套 31 张（1 角色） | ~15 分钟 |
| 生成全套 68 张（2 角色） | ~30 分钟 |

## 版本历史

| 版本 | 日期 | 说明 |
|------|------|------|
| v1.1.0 | 2026-05-11 | 新增 SD WebUI 后端、MiMo 提示词优化、`check_backend_status` 工具 |
| v1.0.0 | 2026-05-11 | 初始版本，支持 DALL-E 兼容 API |

## 许可证

MIT
