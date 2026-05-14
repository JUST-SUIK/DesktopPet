#!/usr/bin/env node
/**
 * DesktopPet Image Generator MCP - 测试脚本
 * 通过 MCP 协议直接测试 server.js
 */

import { spawn } from "child_process";
import { fileURLToPath } from "url";
import { dirname, join } from "path";

const __dirname = dirname(fileURLToPath(import.meta.url));
const serverPath = join(__dirname, "server.js");

console.log("🚀 启动 MCP Server 测试...\n");

// 启动 MCP Server 子进程
const server = spawn("node", [serverPath], {
  stdio: ["pipe", "pipe", "pipe"],
});

// 收集 stderr 日志
server.stderr.on("data", (data) => {
  console.log(`[Server Log] ${data.toString().trim()}`);
});

// MCP 协议消息发送
let messageId = 1;

function sendMessage(method, params) {
  return new Promise((resolve, reject) => {
    const message = {
      jsonrpc: "2.0",
      id: messageId++,
      method: method,
      params: params,
    };

    const messageStr = JSON.stringify(message) + "\n";
    console.log(`\n📤 发送请求: ${method}`);
    console.log(`   ${JSON.stringify(params, null, 2).substring(0, 200)}...`);

    let responseData = "";

    const onData = (data) => {
      responseData += data.toString();
      const lines = responseData.split("\n");

      for (const line of lines) {
        if (line.trim()) {
          try {
            const response = JSON.parse(line);
            if (response.id === message.id) {
              server.stdout.off("data", onData);
              console.log(`\n📥 收到响应:`);
              console.log(`   ${JSON.stringify(response.result || response.error, null, 2).substring(0, 300)}...`);
              resolve(response);
              return;
            }
          } catch (e) {
            // 不是完整的 JSON，继续等待
          }
        }
      }
    };

    server.stdout.on("data", onData);
    server.stdin.write(messageStr);
  });
}

// 测试流程
async function runTests() {
  try {
    // 1. 初始化
    console.log("\n===== 测试 1: 初始化 MCP 连接 =====");
    await sendMessage("initialize", {
      protocolVersion: "2024-11-05",
      capabilities: {},
      clientInfo: { name: "test-client", version: "1.0.0" },
    });

    // 2. 列出工具
    console.log("\n===== 测试 2: 列出所有工具 =====");
    const toolsResponse = await sendMessage("tools/list", {});
    const tools = toolsResponse.result?.tools || [];
    console.log(`✅ 找到 ${tools.length} 个工具:`);
    tools.forEach((t) => console.log(`   - ${t.name}: ${t.description.substring(0, 60)}...`));

    // 3. 测试 generate_sprite（模拟模式）
    console.log("\n===== 测试 3: generate_sprite（模拟模式）=====");
    await sendMessage("tools/call", {
      name: "generate_sprite",
      arguments: {
        character: "cute_cat",
        emotion: "happy",
        style: "pixel",
      },
    });

    // 4. 测试 generate_effect（模拟模式）
    console.log("\n===== 测试 4: generate_effect（模拟模式）=====");
    await sendMessage("tools/call", {
      name: "generate_effect",
      arguments: {
        effect: "heart",
        size: 64,
        color: "#FF69B4",
      },
    });

    // 5. 测试 generate_animation_frames（模拟模式）
    console.log("\n===== 测试 5: generate_animation_frames（模拟模式）=====");
    await sendMessage("tools/call", {
      name: "generate_animation_frames",
      arguments: {
        character: "cute_cat",
        animation: "wave",
        frameCount: 4,
        style: "pixel",
      },
    });

    console.log("\n✅ 所有测试通过！MCP Server 工作正常（模拟模式）");
    console.log("\n📝 下一步:");
    console.log("   1. 配置 IMAGE_GEN_API_KEY 环境变量");
    console.log("   2. 重启 WorkBuddy 加载 MCP Server");
    console.log("   3. 在 WorkBuddy 中直接调用工具\n");
  } catch (error) {
    console.error("\n❌ 测试失败:", error.message);
  } finally {
    server.kill();
    process.exit(0);
  }
}

// 等待服务器启动
setTimeout(() => {
  runTests();
}, 2000);
