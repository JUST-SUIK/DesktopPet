#!/usr/bin/env node
/**
 * DesktopPet Image Generator MCP Server
 * 为桌面宠物项目生成精灵图资源的 MCP 服务
 *
 * 支持三种图像生成后端：
 * 1. Stable Diffusion WebUI API（本地部署，推荐）
 * 2. OpenAI DALL-E 兼容 API（远程 API）
 * 3. 模拟模式（无 API Key 时）
 *
 * 支持 MiMo API 进行提示词优化（可选）
 */

import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { StdioServerTransport } from "@modelcontextprotocol/sdk/server/stdio.js";
import { z } from "zod";
import axios from "axios";
import fs from "fs";
import path from "path";
import { fileURLToPath } from "url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));

// ========== 配置读取 ==========
const SD_WEBUI_URL = process.env.SD_WEBUI_URL || "http://127.0.0.1:7860";
const IMAGE_GEN_API_KEY = process.env.IMAGE_GEN_API_KEY || "";
const IMAGE_GEN_API_BASE = process.env.IMAGE_GEN_API_BASE || "https://api.openai.com/v1";
const MIMO_API_KEY = process.env.MIMO_API_KEY || "";
const MIMO_API_BASE = process.env.MIMO_API_BASE || "https://token-plan-cn.xiaomimimo.com/v1";

// ========== 提示词模板 ==========
const CHARACTER_DESC = {
  cute_cat: "cute cat girl, cat ears, cat tail, blush cheeks, big round eyes, pastel pink and white color scheme",
  tsundere_bunny: "tsundere bunny girl, long rabbit ears, small pouty mouth, soft but sharp eyes, purple and white color scheme",
};

const EMOTION_PROMPTS = {
  idle: "neutral standing pose, slight breathing motion, peaceful expression",
  happy: "eyes curved like crescents, gentle smiling mouth, joyful expression, cheerful",
  sad: "droopy eyes, slight frown, melancholic expression, teary eyes",
  angry: "furrowed brows, pouty lips, annoyed expression, angry face",
  surprised: "wide open eyes, open mouth, shocked expression, surprised face",
  thinking: "eyes looking upward, hand on chin, contemplative expression, thinking",
  sleeping: "eyes closed, peaceful sleeping face, small Zzz symbols above head",
  focused: "intense focused eyes, serious expression, determined look, concentrated",
  tired: "half-closed eyes, yawning mouth, exhausted expression, sleepy",
  bored: "unfocused eyes looking sideways, sighing expression, bored face",
};

const ANIMATION_PROMPTS = {
  idle: "in idle animation pose, slight body movement, breathing motion, gentle sway",
  wave: "waving hand gesture, friendly greeting pose, arm moving up and down",
  jump: "jumping up happily, both arms raised, excited pose, in the air",
  dragged: "being dragged helplessly, struggling expression, floppy limbs, being pulled",
  sleep: "sleeping peacefully, gentle breathing motion, occasional twitch, lying down",
};

const EFFECT_DESC = {
  bubble: "speech bubble outline, white border, transparent background, comic style speech bubble",
  heart: "pink heart shape, glowing, cute style, solid color, no background",
  sweat: "sweat drop, blue translucent, anime style, single drop shape, transparent background",
  anger: "anger vein popping symbol, red, anime style, angry mark, transparent background",
  star: "sparkling star, yellow, glowing effect, shiny, transparent background",
  zzz: "ZZZ text symbols, blue, sleeping indication, floating Z letters, transparent background",
};

// ========== 图像生成后端选择 ==========

/**
 * 判断当前使用哪个图像生成后端
 */
function getImageBackend() {
  // 优先使用 SD WebUI（本地）
  if (process.env.SD_WEBUI_URL) {
    return "sd_webui";
  }
  // 其次使用 DALL-E 兼容 API
  if (IMAGE_GEN_API_KEY) {
    return "openai_compatible";
  }
  // 模拟模式
  return "simulated";
}

/**
 * 调用 MiMo API 优化/翻译提示词
 */
async function enhancePromptWithMimo(basePrompt, character, emotion, animation) {
  if (!MIMO_API_KEY) {
    console.error("[server] 未配置 MIMO_API_KEY，跳过提示词优化");
    return basePrompt;
  }

  try {
    const systemPrompt = `你是一个专业的 AI 绘画提示词工程师，擅长将简单的描述转化为详细、有效的 Stable Diffusion 提示词。
要求：
1. 只输出优化后的英文提示词，不要有任何解释或中文
2. 提示词要用逗号分隔，适合 Stable Diffusion
3. 包含质量词如 best quality, masterpiece
4. 明确指定透明背景、游戏精灵图风格
5. 长度控制在 100 个 token 以内`;

    const userPrompt = `请将以下桌面宠物精灵图描述转化为 Stable Diffusion 提示词：
角色：${character}
${emotion ? `情绪：${emotion}` : ""}
${animation ? `动画：${animation}` : ""}
基础描述：${basePrompt}

要求：输出逗号分隔的英文提示词，适合生成 128x128 透明背景的像素风/卡通风格游戏精灵图。`;

    const response = await axios.post(
      `${MIMO_API_BASE}/chat/completions`,
      {
        model: "mimo-v2.5",
        messages: [
          { role: "system", content: systemPrompt },
          { role: "user", content: userPrompt },
        ],
        temperature: 0.7,
        max_tokens: 200,
      },
      {
        headers: {
          Authorization: `Bearer ${MIMO_API_KEY}`,
          "Content-Type": "application/json",
        },
        timeout: 15000,
      }
    );

    const enhanced = response.data.choices?.[0]?.message?.content?.trim();
    if (enhanced) {
      console.error(`[server] MiMo 提示词优化成功: ${enhanced.substring(0, 80)}...`);
      return enhanced;
    }
  } catch (error) {
    console.error("[server] MiMo 提示词优化失败，使用原始提示词:", error.message);
  }

  return basePrompt;
}

/**
 * 调用 Stable Diffusion WebUI API 生成图像
 */
async function generateImageWithSDWebUI(prompt, negativePrompt, options = {}) {
  const sdUrl = process.env.SD_WEBUI_URL || "http://127.0.0.1:7860";

  // 检查 SD WebUI 是否可达
  try {
    await axios.get(`${sdUrl}/sdapi/v1/sd-models`, { timeout: 3000 });
  } catch (error) {
    throw new Error(`Stable Diffusion WebUI 不可达（${sdUrl}），请确保已启动 WebUI 并开启 API 模式。启动参数：--api`);
  }

  const width = options.width || 512;
  const height = options.height || 512;

  const payload = {
    prompt: prompt,
    negative_prompt: negativePrompt || "low quality, worst quality, blurry, fuzzy, deformed, ugly, text, watermark",
    styles: [],
    seed: -1,
    sampler_name: "Euler a",
    steps: 20,
    cfg_scale: 7,
    width: width,
    height: height,
    restore_faces: false,
    tiling: false,
    n_iter: 1,
    batch_size: 1,
  };

  console.error(`[server] 调用 SD WebUI 生成图像: ${sdUrl}/sdapi/v1/txt2img`);
  console.error(`[server] 提示词: ${prompt.substring(0, 100)}...`);

  const response = await axios.post(`${sdUrl}/sdapi/v1/txt2img`, payload, {
    timeout: 120000, // 2分钟超时
  });

  const imageBase64 = response.data.images?.[0];
  if (!imageBase64) {
    throw new Error("SD WebUI 返回数据中没有图像，请检查模型是否已加载");
  }

  return {
    success: true,
    imageBase64: imageBase64,
    metadata: {
      backend: "sd_webui",
      model: response.data.info?.model || "unknown",
    },
  };
}

/**
 * 调用 OpenAI DALL-E 兼容 API 生成图像
 */
async function generateImageWithOpenAI(prompt, options = {}) {
  const response = await axios.post(
    `${IMAGE_GEN_API_BASE}/images/generations`,
    {
      model: "dall-e-3",
      prompt: prompt,
      n: 1,
      size: "1024x1024",
      response_format: "b64_json",
      ...options,
    },
    {
      headers: {
        Authorization: `Bearer ${IMAGE_GEN_API_KEY}`,
        "Content-Type": "application/json",
      },
      timeout: 60000,
    }
  );

  return {
    success: true,
    imageBase64: response.data.data[0].b64_json,
    revisedPrompt: response.data.data[0].revised_prompt,
  };
}

/**
 * 主图像生成函数 - 自动选择后端
 */
async function generateImage(prompt, options = {}) {
  const backend = getImageBackend();
  console.error(`[server] 使用图像生成后端: ${backend}`);

  if (backend === "sd_webui") {
    try {
      return await generateImageWithSDWebUI(prompt, options.negative_prompt, options);
    } catch (error) {
      console.error("[server] SD WebUI 生成失败:", error.message);
      // 如果 SD WebUI 失败且有配置 OpenAI，自动降级
      if (IMAGE_GEN_API_KEY) {
        console.error("[server] 降级使用 OpenAI 兼容 API");
        return await generateImageWithOpenAI(prompt, options);
      }
      throw error;
    }
  }

  if (backend === "openai_compatible") {
    try {
      return await generateImageWithOpenAI(prompt, options);
    } catch (error) {
      console.error("[server] OpenAI 兼容 API 调用失败:", error.message);
      return { success: false, error: error.message };
    }
  }

  // 模拟模式
  console.error("[server] 未配置图像生成 API，使用模拟模式");
  const placeholderPng = "iVBORw0KGgoAAAANSUhEUgAAAIAAAACACAYAAADDPmHLAAAABGdBTUEAALGPC/xhBQAAAAlwSFlzAAAOwQAADsEBuJFr7QAAAAd0SU1FB+cEDQAAAX1JREFUeF7t1DEBwDAQwLCHf6djYB94aUVwLzOz9wsAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAHhZa+8z+/u59/0AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD82to7AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAPrb2DgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAgI+tvQMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA+B8Tc3MzMzMzMzMzMzMzMzMzMw==";
  return { simulated: true, prompt, imageBase64: placeholderPng };
}

/**
 * 构建完整的图像生成提示词
 */
function buildPrompt(params) {
  const { character, emotion, animation, effect, style, frameIndex, totalFrames } = params;

  let prompt = "";

  // 基础描述
  const characterDesc = CHARACTER_DESC[character] || character;
  prompt += `${characterDesc} character`;

  // 情绪或动画描述
  if (emotion && EMOTION_PROMPTS[emotion]) {
    prompt += `, ${EMOTION_PROMPTS[emotion]}`;
  }
  if (animation && ANIMATION_PROMPTS[animation]) {
    prompt += `, ${ANIMATION_PROMPTS[animation]}`;
  }
  if (effect && EFFECT_DESC[effect]) {
    prompt += `, ${EFFECT_DESC[effect]}`;
  }

  // 风格
  const styleDesc = {
    pixel: "pixel art style, 8-bit aesthetic, crisp pixels, pixel art sprite",
    cartoon: "cartoon style, cute, soft colors, clean lines, Disney style",
    anime: "anime style, vibrant colors, expressive, Kyoto Animation style",
  };
  prompt += `, ${styleDesc[style] || styleDesc.cartoon}`;

  // 技术规格
  prompt += `, transparent background, PNG format, centered character, game sprite sheet, high quality, best quality, masterpiece`;

  // 帧信息（用于动画）
  if (frameIndex !== undefined && totalFrames) {
    const frameDesc = [
      "starting pose of the animation, frame 1 of 4",
      "mid-motion pose of the animation, frame 2 of 4",
      "transition pose of the animation, frame 3 of 4",
      "ending pose of the animation, frame 4 of 4",
    ];
    prompt += `, ${frameDesc[frameIndex] || `frame ${frameIndex + 1} of ${totalFrames}`}`;
  }

  return prompt;
}

/**
 * 将 Base64 图像数据保存到文件，自动缩放到目标尺寸
 */
async function saveImageToFile(base64Data, filePath, targetWidth = 128, targetHeight = 128) {
  try {
    const dir = path.dirname(filePath);
    await fs.promises.mkdir(dir, { recursive: true });
    const imageBuffer = Buffer.from(base64Data, "base64");

    // 尝试使用 sharp 缩放图像（如果已安装）
    try {
      const sharp = (await import("sharp")).default;
      const resizedBuffer = await sharp(imageBuffer)
        .resize(targetWidth, targetHeight, { fit: "contain", background: { r: 0, g: 0, b: 0, alpha: 0 } })
        .png()
        .toBuffer();
      await fs.promises.writeFile(filePath, resizedBuffer);
      console.error(`[server] 图像已缩放至 ${targetWidth}x${targetHeight} 并保存: ${filePath}`);
    } catch (sharpError) {
      // sharp 未安装，直接保存原始图像
      await fs.promises.writeFile(filePath, imageBuffer);
      console.error(`[server] 图像已保存（未缩放）: ${filePath}，安装 sharp 可自动缩放: npm install sharp`);
    }

    return true;
  } catch (error) {
    console.error("[server] 保存文件失败:", error.message);
    return false;
  }
}

// ========== MCP Server 初始化 ==========

const server = new McpServer({
  name: "desktopt-pet-image-generator",
  version: "1.1.0",
});

// ========== 工具 1: 生成单个精灵图 ==========
server.tool(
  "generate_sprite",
  `生成桌面宠物的单个精灵图。支持两个角色（小可爱猫娘 cute_cat、傲娇兔 tsundere_bunny）的多种情绪状态。

【调用示例】
- 生成小可爱的开心状态：character="cute_cat", emotion="happy"
- 生成傲娇兔的生气状态：character="tsundere_bunny", emotion="angry"
- 生成动画帧：character="cute_cat", animation="wave", frameIndex=0, totalFrames=4

【后端说明】
优先级：SD WebUI 本地 > OpenAI 兼容 API > 模拟模式
配置 SD_WEBUI_URL 环境变量使用本地 SD 生成。

返回 Base64 编码的 PNG 图像数据，可选择保存到指定文件路径。`,
  {
    character: z.enum(["cute_cat", "tsundere_bunny"]).describe(
      "角色名称：cute_cat(小可爱猫娘) 或 tsundere_bunny(傲娇兔)"
    ),
    emotion: z
      .enum([
        "idle", "happy", "sad", "angry", "surprised",
        "thinking", "sleeping", "focused", "tired", "bored",
      ])
      .optional()
      .describe("情绪状态（与 animation 二选一）"),
    animation: z
      .enum(["idle", "wave", "jump", "dragged", "sleep"])
      .optional()
      .describe("动画类型（与 emotion 二选一）"),
    frameIndex: z.number().min(0).max(3).optional().describe("动画帧编号 0-3，仅当指定 animation 时使用"),
    totalFrames: z.number().min(1).max(4).default(4).describe("动画总帧数，默认 4"),
    style: z.enum(["pixel", "cartoon", "anime"]).default("pixel").describe("图像风格：pixel(像素风)/cartoon(卡通)/anime(动漫)"),
    width: z.number().default(128).describe("输出图像宽度，默认 128"),
    height: z.number().default(128).describe("输出图像高度，默认 128"),
    useMimo: z.boolean().default(true).describe("是否使用 MiMo 优化提示词，默认 true"),
    savePath: z.string().optional().describe("可选：保存文件的绝对路径（如 E:/DesktopPet/Assets/Characters/CuteCat/happy.png）"),
  },
  async ({ character, emotion, animation, frameIndex, totalFrames, style, width, height, useMimo, savePath }) => {
    try {
      // 构建基础提示词
      let prompt = buildPrompt({ character, emotion, animation, style, frameIndex, totalFrames });
      console.error(`[generate_sprite] 基础提示词: ${prompt.substring(0, 100)}...`);

      // 使用 MiMo 优化提示词（如果启用）
      if (useMimo && MIMO_API_KEY) {
        prompt = await enhancePromptWithMimo(prompt, character, emotion, animation);
      }

      // 调用图像生成
      const result = await generateImage(prompt, {
        width: 512,
        height: 512,
        negative_prompt: "low quality, worst quality, blurry, deformed, ugly, text, watermark, signature",
      });

      if (result.simulated) {
        let savedPath = null;
        if (savePath && result.imageBase64) {
          await saveImageToFile(result.imageBase64, savePath, width, height);
          savedPath = savePath;
        }
        return {
          content: [{
            type: "text",
            text: JSON.stringify({
              success: true,
              simulated: true,
              message: "模拟模式：请配置 SD_WEBUI_URL 或 IMAGE_GEN_API_KEY 以生成真实图像",
              prompt: prompt,
              filePath: savedPath,
              metadata: { character, emotion, animation, frameIndex, width, height, format: "PNG" },
            }, null, 2),
          }],
        };
      }

      if (!result.success) {
        return {
          content: [{ type: "text", text: JSON.stringify({ success: false, error: result.error }, null, 2) }],
        };
      }

      // 保存文件
      let savedPath = null;
      if (savePath && result.imageBase64) {
        await saveImageToFile(result.imageBase64, savePath, width, height);
        savedPath = savePath;
      }

      return {
        content: [{
          type: "text",
          text: JSON.stringify({
            success: true,
            imageData: result.imageBase64,
            filePath: savedPath,
            revisedPrompt: result.revisedPrompt,
            metadata: { character, emotion, animation, frameIndex, width, height, format: "PNG" },
          }, null, 2),
        }],
      };
    } catch (error) {
      return {
        content: [{ type: "text", text: JSON.stringify({ success: false, error: error.message }, null, 2) }],
      };
    }
  }
);

// ========== 工具 2: 生成角色全套精灵图 ==========
server.tool(
  "generate_character_sprites",
  `批量生成一个角色的全套精灵图资源，包括所有情绪状态和动画帧。

【自动生成内容】
- 10个情绪状态图（idle, happy, sad, angry, surprised, thinking, sleeping, focused, tired, bored）
- 5个动画各4帧（idle, wave, jump, dragged, sleep）
- 角色头像（avatar.png）

【后端说明】优先级：SD WebUI 本地 > OpenAI 兼容 API > 模拟模式

可选是否包含特效元素。返回所有生成的图像数据和文件路径。`,
  {
    character: z.enum(["cute_cat", "tsundere_bunny"]).describe("角色名称"),
    style: z.enum(["pixel", "cartoon", "anime"]).default("pixel").describe("图像风格"),
    includeAnimations: z.boolean().default(true).describe("是否包含动画帧，默认 true"),
    includeEffects: z.boolean().default(false).describe("是否生成特效元素，默认 false"),
    useMimo: z.boolean().default(true).describe("是否使用 MiMo 优化提示词，默认 true"),
    saveDir: z.string().optional().describe("保存目录（如 E:/DesktopPet/Assets/Characters/CuteCat），不指定则只返回图像数据"),
  },
  async ({ character, style, includeAnimations, includeEffects, useMimo, saveDir }) => {
    try {
      const results = [];
      const emotions = ["idle", "happy", "sad", "angry", "surprised", "thinking", "sleeping", "focused", "tired", "bored"];
      const animations = ["idle", "wave", "jump", "dragged", "sleep"];

      // 生成情绪状态图
      for (const emotion of emotions) {
        console.error(`[generate_character_sprites] 生成情绪图: ${character}/${emotion}`);
        let prompt = buildPrompt({ character, emotion, style });
        if (useMimo && MIMO_API_KEY) {
          prompt = await enhancePromptWithMimo(prompt, character, emotion, null);
        }

        const result = await generateImage(prompt, { width: 512, height: 512 });

        if (result.simulated) {
          results.push({ success: true, simulated: true, metadata: { character, emotion, width: 128, height: 128, format: "PNG" } });
          continue;
        }

        if (result.success) {
          let filePath = null;
          if (saveDir) {
            const fileName = `${emotion}.png`;
            const fullPath = path.join(saveDir, fileName);
            await saveImageToFile(result.imageBase64, fullPath);
            filePath = fullPath;
          }
          results.push({ success: true, imageData: result.imageBase64, filePath, metadata: { character, emotion, width: 128, height: 128, format: "PNG" } });
        } else {
          results.push({ success: false, error: result.error, metadata: { character, emotion } });
        }
      }

      // 生成动画帧
      if (includeAnimations) {
        for (const animation of animations) {
          for (let frame = 0; frame < 4; frame++) {
            console.error(`[generate_character_sprites] 生成动画帧: ${character}/${animation}_${String(frame + 1).padStart(2, "0")}`);
            let prompt = buildPrompt({ character, animation, frameIndex: frame, totalFrames: 4, style });
            if (useMimo && MIMO_API_KEY) {
              prompt = await enhancePromptWithMimo(prompt, character, null, animation);
            }

            const result = await generateImage(prompt, { width: 512, height: 512 });

            if (result.simulated) {
              results.push({ success: true, simulated: true, metadata: { character, animation, frameIndex: frame, width: 128, height: 128, format: "PNG" } });
              continue;
            }

            if (result.success) {
              let filePath = null;
              if (saveDir) {
                const fileName = `${animation}_${String(frame + 1).padStart(2, "0")}.png`;
                const fullPath = path.join(saveDir, fileName);
                await saveImageToFile(result.imageBase64, fullPath);
                filePath = fullPath;
              }
              results.push({ success: true, imageData: result.imageBase64, filePath, metadata: { character, animation, frameIndex: frame, width: 128, height: 128, format: "PNG" } });
            } else {
              results.push({ success: false, error: result.error, metadata: { character, animation, frameIndex: frame } });
            }
          }
        }
      }

      // 生成头像
      console.error(`[generate_character_sprites] 生成头像: ${character}/avatar`);
      let avatarPrompt = buildPrompt({ character, emotion: "happy", style }) + ", close-up portrait, avatar style, face centered";
      if (useMimo && MIMO_API_KEY) {
        avatarPrompt = await enhancePromptWithMimo(avatarPrompt, character, "happy", null);
      }
      const avatarResult = await generateImage(avatarPrompt, { width: 512, height: 512 });

      if (avatarResult.success && saveDir) {
        const avatarPath = path.join(saveDir, "avatar.png");
        await saveImageToFile(avatarResult.imageBase64, avatarPath);
        results.push({ success: true, imageData: avatarResult.imageBase64, filePath: avatarPath, metadata: { character, type: "avatar", width: 128, height: 128, format: "PNG" } });
      }

      const successCount = results.filter((r) => r.success).length;
      return {
        content: [{ type: "text", text: JSON.stringify({
          success: true, totalGenerated: results.length, successCount,
          results, message: `成功生成 ${successCount}/${results.length} 张精灵图`,
        }, null, 2) }],
      };
    } catch (error) {
      return {
        content: [{ type: "text", text: JSON.stringify({ success: false, error: error.message }, null, 2) }],
      };
    }
  }
);

// ========== 工具 3: 生成动画帧序列 ==========
server.tool(
  "generate_animation_frames",
  `生成指定动画的帧序列（1-4帧）。支持 idle(待机)、wave(挥手)、jump(跳跃)、dragged(拖拽)、sleep(睡觉) 五种动画。

返回各帧的 Base64 数据，可选择保存到指定目录。`,
  {
    character: z.enum(["cute_cat", "tsundere_bunny"]).describe("角色名称"),
    animation: z.enum(["idle", "wave", "jump", "dragged", "sleep"]).describe("动画类型"),
    frameCount: z.number().min(1).max(4).default(4).describe("帧数量，默认 4"),
    style: z.enum(["pixel", "cartoon", "anime"]).default("pixel").describe("图像风格"),
    useMimo: z.boolean().default(true).describe("是否使用 MiMo 优化提示词"),
    saveDir: z.string().optional().describe("保存目录，文件名为 {animation}_01.png ~ {animation}_04.png"),
  },
  async ({ character, animation, frameCount, style, useMimo, saveDir }) => {
    try {
      const results = [];
      for (let frame = 0; frame < frameCount; frame++) {
        console.error(`[generate_animation_frames] 生成帧: ${animation}_${frame + 1}`);
        let prompt = buildPrompt({ character, animation, frameIndex: frame, totalFrames: frameCount, style });
        if (useMimo && MIMO_API_KEY) {
          prompt = await enhancePromptWithMimo(prompt, character, null, animation);
        }

        const result = await generateImage(prompt, { width: 512, height: 512 });

        if (result.simulated) {
          results.push({ success: true, simulated: true, metadata: { character, animation, frameIndex: frame, width: 128, height: 128, format: "PNG" } });
          continue;
        }

        if (result.success) {
          let filePath = null;
          if (saveDir) {
            const fileName = `${animation}_${String(frame + 1).padStart(2, "0")}.png`;
            const fullPath = path.join(saveDir, fileName);
            await saveImageToFile(result.imageBase64, fullPath);
            filePath = fullPath;
          }
          results.push({ success: true, imageData: result.imageBase64, filePath, metadata: { character, animation, frameIndex: frame, width: 128, height: 128, format: "PNG" } });
        } else {
          results.push({ success: false, error: result.error, metadata: { character, animation, frameIndex: frame } });
        }
      }

      const successCount = results.filter((r) => r.success).length;
      return {
        content: [{ type: "text", text: JSON.stringify({
          success: true, animation, frameCount, successCount, results,
          message: `成功生成 ${animation} 动画的 ${successCount}/${frameCount} 帧`,
        }, null, 2) }],
      };
    } catch (error) {
      return {
        content: [{ type: "text", text: JSON.stringify({ success: false, error: error.message }, null, 2) }],
      };
    }
  }
);

// ========== 工具 4: 生成特效元素 ==========
server.tool(
  "generate_effect",
  `生成桌面宠物使用的特效元素图像，包括气泡框(bubble)、心心(heart)、汗滴(sweat)、愤怒符号(anger)、星星(star)、zzz(zzz)。

返回 Base64 编码的 PNG 图像，透明背景，可选择保存路径。`,
  {
    effect: z.enum(["bubble", "heart", "sweat", "anger", "star", "zzz"]).describe("特效类型"),
    size: z.number().default(64).describe("图像尺寸，默认 64x64"),
    color: z.string().optional().describe("颜色（十六进制），如 #FF69B4"),
    useMimo: z.boolean().default(true).describe("是否使用 MiMo 优化提示词"),
    savePath: z.string().optional().describe("保存文件的绝对路径"),
  },
  async ({ effect, size, color, useMimo, savePath }) => {
    try {
      const effectDesc = EFFECT_DESC[effect] || effect;
      const colorDesc = color ? `, color: ${color}` : "";
      let prompt = `A ${effectDesc}, ${size}x${size} pixels, transparent background, PNG format, game UI element, cute style${colorDesc}`;

      if (useMimo && MIMO_API_KEY) {
        prompt = await enhancePromptWithMimo(prompt, null, null, null);
      }

      console.error(`[generate_effect] 生成特效: ${effect}, prompt: ${prompt.substring(0, 100)}...`);

      const result = await generateImage(prompt, { width: 512, height: 512 });

      if (result.simulated) {
        return {
          content: [{ type: "text", text: JSON.stringify({
            success: true, simulated: true,
            message: "模拟模式：请配置 SD_WEBUI_URL 或 IMAGE_GEN_API_KEY 以生成真实图像",
            prompt: prompt, metadata: { effect, size, format: "PNG" },
          }, null, 2) }],
        };
      }

      if (!result.success) {
        return {
          content: [{ type: "text", text: JSON.stringify({ success: false, error: result.error }, null, 2) }],
        };
      }

      let filePath = null;
      if (savePath && result.imageBase64) {
        await saveImageToFile(result.imageBase64, savePath, size, size);
        filePath = savePath;
      }

      return {
        content: [{ type: "text", text: JSON.stringify({
          success: true, imageData: result.imageBase64, filePath,
          revisedPrompt: result.revisedPrompt, metadata: { effect, size, format: "PNG" },
        }, null, 2) }],
      };
    } catch (error) {
      return {
        content: [{ type: "text", text: JSON.stringify({ success: false, error: error.message }, null, 2) }],
      };
    }
  }
);

// ========== 工具 5: 检查图像生成后端状态 ==========
server.tool(
  "check_backend_status",
  `检查当前图像生成后端的连接状态。
  
返回各后端（SD WebUI、OpenAI API、MiMo API）的可用状态，帮助你确认配置是否正确。`,
  {},
  async () => {
    const status = {
      sd_webui: { configured: false, reachable: false, url: "" },
      openai_compatible: { configured: false, reachable: false, base: "" },
      mimo: { configured: false, reachable: false },
      active_backend: getImageBackend(),
    };

    // 检查 SD WebUI
    if (process.env.SD_WEBUI_URL) {
      status.sd_webui.configured = true;
      status.sd_webui.url = process.env.SD_WEBUI_URL;
      try {
        await axios.get(`${process.env.SD_WEBUI_URL}/sdapi/v1/sd-models`, { timeout: 3000 });
        status.sd_webui.reachable = true;
      } catch (e) {
        status.sd_webui.error = "无法连接，请确保 SD WebUI 已启动并开启 --api 参数";
      }
    }

    // 检查 OpenAI 兼容 API
    if (IMAGE_GEN_API_KEY) {
      status.openai_compatible.configured = true;
      status.openai_compatible.base = IMAGE_GEN_API_BASE;
      try {
        await axios.get(`${IMAGE_GEN_API_BASE}/models`, {
          headers: { Authorization: `Bearer ${IMAGE_GEN_API_KEY}` },
          timeout: 3000,
        });
        status.openai_compatible.reachable = true;
      } catch (e) {
        // /models 端点可能不存在，尝试基础连接
        status.openai_compatible.note = "API Key 已配置，但无法验证连接（将在实际调用时测试）";
      }
    }

    // 检查 MiMo API
    if (MIMO_API_KEY) {
      status.mimo.configured = true;
      try {
        await axios.post(`${MIMO_API_BASE}/chat/completions`, {
          model: "mimo-v2.5",
          messages: [{ role: "user", content: "test" }],
          max_tokens: 5,
        }, {
          headers: { Authorization: `Bearer ${MIMO_API_KEY}` },
          timeout: 5000,
        });
        status.mimo.reachable = true;
      } catch (e) {
        status.mimo.error = e.message;
      }
    }

    return {
      content: [{ type: "text", text: JSON.stringify(status, null, 2) }],
    };
  }
);

// ========== 启动服务器 ==========
async function main() {
  const transport = new StdioServerTransport();
  await server.connect(transport);
  console.error(`[server] DesktopPet Image Generator MCP Server v1.1.0 已启动`);
  console.error(`[server] 当前后端: ${getImageBackend()}`);
  if (process.env.SD_WEBUI_URL) console.error(`[server] SD WebUI: ${process.env.SD_WEBUI_URL}`);
  if (MIMO_API_KEY) console.error(`[server] MiMo API: 已配置`);
}

main().catch((error) => {
  console.error("[server] 启动失败:", error);
  process.exit(1);
});
