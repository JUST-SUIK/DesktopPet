/**
 * DesktopPet Image Generator MCP - 使用示例
 * 
 * 注意：这些示例用于在 Claude Code / WorkBuddy 中调用 MCP 工具
 * 而不是在普通 Node.js 脚本中运行
 */

// ========== 示例 1: 生成单个精灵图 ==========

/**
 * 在 Claude Code 中调用：
 * 
 * "请帮我生成小可爱（cute_cat）的开心状态精灵图，
 *  风格为像素风，保存到 E:/DesktopPet/Assets/Characters/CuteCat/happy.png"
 * 
 * 等效于调用：
 */
{
  "tool": "generate_sprite",
  "params": {
    "character": "cute_cat",
    "emotion": "happy",
    "style": "pixel",
    "width": 128,
    "height": 128,
    "savePath": "E:/DesktopPet/Assets/Characters/CuteCat/happy.png"
  }
}

// ========== 示例 2: 生成动画帧 ==========

/**
 * 在 Claude Code 中调用：
 * 
 * "生成傲娇兔（tsundere_bunny）的挥手动画 4 帧，
 *  保存到 E:/DesktopPet/Assets/Characters/TsundereBunny/"
 * 
 * 等效于调用：
 */
{
  "tool": "generate_animation_frames",
  "params": {
    "character": "tsundere_bunny",
    "animation": "wave",
    "frameCount": 4,
    "style": "pixel",
    "saveDir": "E:/DesktopPet/Assets/Characters/TsundereBunny"
  }
}

// ========== 示例 3: 批量生成角色全套资源 ==========

/**
 * 在 Claude Code 中调用：
 * 
 * "帮我生成小可爱（cute_cat）的全套精灵图资源，
 *  包括所有情绪状态和动画帧，保存到 E:/DesktopPet/Assets/Characters/CuteCat/"
 * 
 * 等效于调用：
 */
{
  "tool": "generate_character_sprites",
  "params": {
    "character": "cute_cat",
    "style": "pixel",
    "includeAnimations": true,
    "includeEffects": false,
    "saveDir": "E:/DesktopPet/Assets/Characters/CuteCat"
  }
}

// ========== 示例 4: 生成特效元素 ==========

/**
 * 在 Claude Code 中调用：
 * 
 * "生成一个心心特效图片，粉色，64x64，
 *  保存到 E:/DesktopPet/Assets/Effects/heart.png"
 * 
 * 等效于调用：
 */
{
  "tool": "generate_effect",
  "params": {
    "effect": "heart",
    "size": 64,
    "color": "#FF69B4",
    "savePath": "E:/DesktopPet/Assets/Effects/heart.png"
  }
}

// ========== 示例 5: 生成所有角色和特效（完整流程）==========

/**
 * 在 Claude Code 中调用完整流程：
 * 
 * "请帮我完成以下任务：
 *  1. 生成小可爱（cute_cat）的全套精灵图，保存到 E:/DesktopPet/Assets/Characters/CuteCat/
 *  2. 生成傲娇兔（tsundere_bunny）的全套精灵图，保存到 E:/DesktopPet/Assets/Characters/TsundereBunny/
 *  3. 生成所有特效元素，保存到 E:/DesktopPet/Assets/Effects/
 *  风格都使用像素风"
 */

// ========== 提示词调优建议 ==========

/**
 * 如果生成的图像不符合预期，可以通过以下方式优化：
 * 
 * 1. 调整 style 参数：
 *    - "pixel": 像素风，适合复古游戏风格
 *    - "cartoon": 卡通风格，线条柔和
 *    - "anime": 动漫风格，色彩鲜艳
 * 
 * 2. 修改提示词模板：
 *    编辑 server.js 中的 PROMPT_TEMPLATES 部分
 * 
 * 3. 使用 DALL-E 3 的 quality 和 style 参数：
 *    在 generateImage() 函数中添加：
 *    - quality: "hd" (高清) 或 "standard" (标准)
 *    - style: "vivid" (鲜艳) 或 "natural" (自然)
 */

console.log("这些是在 Claude Code / WorkBuddy 中调用的示例");
console.log("实际使用时，直接向 AI 描述你的需求即可");
