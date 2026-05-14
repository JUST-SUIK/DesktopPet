# DesktopPet 精灵图生成 MCP 需求文档

**项目名称**: DesktopPet Image Generator MCP  
**用途**: 为桌面宠物项目生成精灵图资源  
**交付物**: 可直接调用的 MCP 服务

---

## 1. 项目背景

DesktopPet 是一个 Windows 桌面宠物应用，需要大量的精灵图资源来实现：
- 角色外观（身体、表情）
- 动画帧序列
- 不同情绪状态的表现

### 1.1 当前需求

需要生成 **2 个角色** 的完整精灵图集：

| 角色 | 风格 | 性格特点 |
|------|------|----------|
| 小可爱 (Cute Cat) | 像素风/卡通猫娘 | 可爱、软萌、爱撒娇 |
| 傲娇兔 (Tsundere Bunny) | 像素风/卡通兔子 | 傲娇、毒舌、关心人 |

---

## 2. 图像规格要求

### 2.1 基础规格

| 属性 | 值 | 说明 |
|------|-----|------|
| 尺寸 | 128x128 像素 | 单帧大小 |
| 格式 | PNG | 支持透明背景 |
| 颜色模式 | RGBA | 需要透明通道 |
| 背景 | 透明 | 纯透明背景 |
| 风格 | 像素风/卡通 | 与桌面宠物风格匹配 |

### 2.2 角色设计要求

#### 小可爱 (Cute Cat)
- **外观**: 猫娘形象，大眼睛，粉色系
- **特征**: 猫耳朵、猫尾巴、腮红
- **表情**: 圆润、可爱、柔和
- **配色**: 粉色、白色、浅蓝色为主

#### 傲娇兔 (Tsundere Bunny)
- **外观**: 兔子形象，有点凶但可爱
- **特征**: 长耳朵、兔尾巴、微微撅嘴
- **表情**: 傲娇、不屑、但眼神柔和
- **配色**: 紫色、白色、红色为主

---

## 3. 精灵图清单

### 3.1 每个角色需要的精灵图

#### 基础状态（每状态 1 帧，共 10 帧）

| 状态 | 文件名 | 描述 |
|------|--------|------|
| 待机 | `idle.png` | 默认站立状态，微微呼吸动画 |
| 开心 | `happy.png` | 眼睛弯弯，嘴巴微笑 |
| 难过 | `sad.png` | 眼睛下垂，嘴角下弯 |
| 生气 | `angry.png` | 眉毛皱起，嘴巴紧闭 |
| 惊讶 | `surprised.png` | 眼睛睁大，嘴巴张开 |
| 思考 | `thinking.png` | 眼睛向上看，手托下巴 |
| 睡觉 | `sleeping.png` | 眼睛闭上，zzz符号 |
| 专注 | `focused.png` | 眼睛有神，表情认真 |
| 疲惫 | `tired.png` | 眼睛半闭，打哈欠 |
| 无聊 | `bored.png` | 眼神涣散，叹气表情 |

#### 动画帧（每动画 4 帧，共 20 帧）

| 动画 | 文件名 | 描述 |
|------|--------|------|
| 待机动画 | `idle_01.png` ~ `idle_04.png` | 呼吸起伏、眨眼、摆动 |
| 挥手动画 | `wave_01.png` ~ `wave_04.png` | 手臂挥动打招呼 |
| 开心跳跃 | `jump_01.png` ~ `jump_04.png` | 开心跳起来 |
| 被拖拽 | `dragged_01.png` ~ `dragged_04.png` | 被抓住时的挣扎表情 |
| 睡觉动画 | `sleep_01.png` ~ `sleep_04.png` | 睡觉时的呼吸、翻身 |

#### 附加元素（可选）

| 元素 | 文件名 | 描述 |
|------|--------|------|
| 气泡框 | `bubble.png` | 对话气泡边框 |
| 心心 | `heart.png` | 好感度提升特效 |
| 汗滴 | `sweat.png` | 尴尬/疲惫特效 |
| 愤怒符号 | `anger.png` | 生气特效 |
| 星星 | `star.png` | 惊讶特效 |
| zzz | `zzz.png` | 睡觉特效 |

### 3.2 文件命名规范

```
Assets/
├── Characters/
│   ├── CuteCat/
│   │   ├── avatar.png           # 角色头像（用于菜单显示）
│   │   ├── idle.png             # 待机状态
│   │   ├── happy.png            # 开心状态
│   │   ├── sad.png              # 难过状态
│   │   ├── angry.png            # 生气状态
│   │   ├── surprised.png        # 惊讶状态
│   │   ├── thinking.png         # 思考状态
│   │   ├── sleeping.png         # 睡觉状态
│   │   ├── focused.png          # 专注状态
│   │   ├── tired.png            # 疲惫状态
│   │   ├── bored.png            # 无聊状态
│   │   ├── idle_01.png          # 待机动画帧1
│   │   ├── idle_02.png          # 待机动画帧2
│   │   ├── idle_03.png          # 待机动画帧3
│   │   ├── idle_04.png          # 待机动画帧4
│   │   ├── wave_01.png          # 挥手动画帧1
│   │   ├── wave_02.png          # 挥手动画帧2
│   │   ├── wave_03.png          # 挥手动画帧3
│   │   ├── wave_04.png          # 挥手动画帧4
│   │   └── ...
│   └── TsundereBunny/
│       └── ... (同样的结构)
└── Effects/
    ├── bubble.png
    ├── heart.png
    ├── sweat.png
    ├── anger.png
    ├── star.png
    └── zzz.png
```

---

## 4. MCP 接口设计

### 4.1 核心功能

```typescript
interface DesktopPetImageGeneratorMCP {
  // 生成单个精灵图
  generateSprite(params: GenerateSpriteParams): Promise<ImageResult>;

  // 生成角色全套精灵图
  generateCharacterSprites(params: GenerateCharacterParams): Promise<ImageResult[]>;

  // 生成动画帧序列
  generateAnimationFrames(params: GenerateAnimationParams): Promise<ImageResult[]>;

  // 生成特效元素
  generateEffect(params: GenerateEffectParams): Promise<ImageResult>;
}
```

### 4.2 参数定义

```typescript
interface GenerateSpriteParams {
  // 角色描述
  character: "cute_cat" | "tsundere_bunny" | string;

  // 情绪状态
  emotion: "idle" | "happy" | "sad" | "angry" | "surprised" |
           "thinking" | "sleeping" | "focused" | "tired" | "bored";

  // 图像规格
  width: number;           // 默认 128
  height: number;          // 默认 128
  style: "pixel" | "cartoon" | "anime";  // 风格

  // 可选：动画帧编号（如果是动画帧）
  frameIndex?: number;     // 0-3，不传则为静态图
  totalFrames?: number;    // 总帧数，默认 4

  // 可选：附加元素
  effects?: ("heart" | "sweat" | "anger" | "star" | "zzz")[];
}

interface GenerateCharacterParams {
  character: "cute_cat" | "tsundere_bunny" | string;
  style: "pixel" | "cartoon" | "anime";
  includeAnimations: boolean;    // 是否包含动画帧
  includeEffects: boolean;       // 是否包含特效
}

interface GenerateAnimationParams {
  character: "cute_cat" | "tsundere_bunny" | string;
  animation: "idle" | "wave" | "jump" | "dragged" | "sleep";
  frameCount: number;            // 帧数量，默认 4
  style: "pixel" | "cartoon" | "anime";
}

interface GenerateEffectParams {
  effect: "bubble" | "heart" | "sweat" | "anger" | "star" | "zzz";
  size: number;                  // 尺寸，默认 64
  color?: string;                // 颜色，如 "#FF69B4"
}
```

### 4.3 返回结果

```typescript
interface ImageResult {
  success: boolean;
  imageData?: string;      // Base64 编码的 PNG 图像
  filePath?: string;       // 如果指定了保存路径
  metadata: {
    character: string;
    emotion?: string;
    animation?: string;
    frameIndex?: number;
    width: number;
    height: number;
    format: string;
  };
  error?: string;
}
```

---

## 5. 使用示例

### 5.1 生成单个精灵图

```typescript
// 生成小可爱的开心状态
const result = await mcp.generateSprite({
  character: "cute_cat",
  emotion: "happy",
  width: 128,
  height: 128,
  style: "pixel"
});

// 保存到文件
if (result.success) {
  await saveToFile("Assets/Characters/CuteCat/happy.png", result.imageData);
}
```

### 5.2 生成角色全套资源

```typescript
// 生成小可爱的全部精灵图
const results = await mcp.generateCharacterSprites({
  character: "cute_cat",
  style: "pixel",
  includeAnimations: true,
  includeEffects: true
});

// 批量保存
for (const result of results) {
  const fileName = `${result.metadata.emotion || result.metadata.animation}`;
  const frameSuffix = result.metadata.frameIndex !== undefined
    ? `_${String(result.metadata.frameIndex + 1).padStart(2, '0')}`
    : '';
  await saveToFile(
    `Assets/Characters/CuteCat/${fileName}${frameSuffix}.png`,
    result.imageData
  );
}
```

### 5.3 生成动画帧

```typescript
// 生成挥手动画的4帧
const frames = await mcp.generateAnimationFrames({
  character: "cute_cat",
  animation: "wave",
  frameCount: 4,
  style: "pixel"
});
```

---

## 6. 技术要求

### 6.1 图像生成模型

推荐使用以下模型之一：
- **DALL-E 3**: 高质量，支持精确控制
- **Stable Diffusion**: 可本地部署，成本低
- **Midjourney**: 风格化强，适合卡通风格

### 6.2 提示词模板

```typescript
const PROMPT_TEMPLATES = {
  base: `A cute {character_type} character in {style} style, 
         128x128 pixels, transparent background, 
         suitable for desktop pet application`,

  emotions: {
    happy: "with a happy expression, smiling eyes, gentle smile",
    sad: "with a sad expression, droopy eyes, slight frown",
    angry: "with an angry expression, furrowed brows, pouty lips",
    // ... 其他情绪
  },

  animations: {
    idle: "in idle pose, slight breathing motion",
    wave: "waving hand gesture",
    jump: "jumping up happily",
    // ... 其他动画
  }
};
```

### 6.3 图像后处理

- 确保透明背景正确
- 统一角色位置（居中）
- 裁剪空白边缘
- 优化文件大小

---

## 7. 输出目录结构

```
DesktopPet-Assets/
├── Characters/
│   ├── CuteCat/
│   │   ├── avatar.png (128x128)
│   │   ├── idle.png
│   │   ├── happy.png
│   │   ├── sad.png
│   │   ├── angry.png
│   │   ├── surprised.png
│   │   ├── thinking.png
│   │   ├── sleeping.png
│   │   ├── focused.png
│   │   ├── tired.png
│   │   ├── bored.png
│   │   ├── idle_01.png ~ idle_04.png
│   │   ├── wave_01.png ~ wave_04.png
│   │   ├── jump_01.png ~ jump_04.png
│   │   ├── dragged_01.png ~ dragged_04.png
│   │   └── sleep_01.png ~ sleep_04.png
│   └── TsundereBunny/
│       └── ... (同样结构)
└── Effects/
    ├── bubble.png (256x128)
    ├── heart.png (64x64)
    ├── sweat.png (64x64)
    ├── anger.png (64x64)
    ├── star.png (64x64)
    └── zzz.png (96x48)
```

---

## 8. 优先级

### P0 - 必须完成
- [ ] 2个角色的10个情绪状态（20张）
- [ ] 2个角色的待机动画（8张）
- [ ] 角色头像（2张）

### P1 - 重要
- [ ] 2个角色的全部动画帧（32张）
- [ ] 对话气泡（1张）

### P2 - 可选
- [ ] 特效元素（5张）
- [ ] 额外表情变体

**总计**: 约 68 张精灵图

---

## 9. 交付要求

### 9.1 MCP 服务
- 可直接调用的 MCP 服务
- 支持批量生成
- 返回 Base64 或保存到指定路径

### 9.2 文档
- API 使用文档
- 提示词调优建议
- 常见问题解答

### 9.3 示例
- 示例代码
- 生成的示例图片

---

## 10. 预算和时间

### 10.1 预计成本

| 项目 | 数量 | 单价 | 总计 |
|------|------|------|------|
| DALL-E 3 调用 | ~70张 | $0.04/张 | ~$2.8 |
| 开发时间 | - | - | 2-3小时 |

### 10.2 时间计划

| 阶段 | 时间 | 产出 |
|------|------|------|
| MCP开发 | 2小时 | 基础接口 |
| 测试调优 | 1小时 | 提示词优化 |
| 批量生成 | 30分钟 | 全部精灵图 |

---

## 附录：WorkBuddy 命令参考

如果需要让 WorkBuddy 开发此 MCP，可以使用以下命令：

```
WorkBuddy，请帮我开发一个 DesktopPet 精灵图生成 MCP，需求文档在：
[粘贴本文档路径或内容]

主要功能：
1. 能够生成桌面宠物的精灵图
2. 支持多个角色（小可爱猫、傲娇兔）
3. 支持多种情绪状态和动画帧
4. 输出 128x128 透明背景的 PNG 图片
5. 可以批量生成一个角色的全套资源

请使用 DALL-E 3 或 Stable Diffusion 作为图像生成后端。
```

---

**文档版本**: 1.0  
**创建日期**: 2026-05-11  
**维护人**: DesktopPet Team
