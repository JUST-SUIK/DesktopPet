# STT 本地语音识别 — 三方案测试

## 目录结构

```
stt-models/
├── whisper/          OpenAI 原版 Whisper (Python)
│   ├── test_stt.bat   ← 双击运行
│   └── test_stt.py
├── faster-whisper/   CTranslate2 加速版 Whisper (Python, 更快)
│   ├── test_stt.bat   ← 双击运行
│   └── test_stt.py
└── whisper.cpp/      C++ 移植版 Whisper (最快, 最低内存)
    ├── test_stt.bat              ← 双击运行
    └── download_whisper_cpp_binary.bat  ← 首次需运行此脚本下载二进制
```

## 快速开始

### 1. OpenAI Whisper (Python)

```bash
cd whisper
test_stt.bat [音频文件.wav]
```

- 首次运行自动 `pip install openai-whisper torch`
- 自动下载 tiny 模型 (~75MB)
- 模型: tiny, CPU 推理

### 2. Faster-Whisper (Python, CTranslate2 加速)

```bash
cd faster-whisper
test_stt.bat [音频文件.wav]
```

- 首次运行自动 `pip install faster-whisper`
- 自动下载 tiny 模型 (~75MB)
- 模型: tiny, int8 量化, CPU 推理
- **通常比原版 Whisper 快 3-4 倍**

### 3. whisper.cpp (C++)

```bash
cd whisper.cpp
# 首次使用: 下载预编译 Windows 二进制
download_whisper_cpp_binary.bat

# 然后测试
test_stt.bat [音频文件.wav]
```

- 首次运行自动下载 base 模型 (~142MB)
- 模型: base, CPU 推理
- **最快方案，内存占用最低**

## 默认测试音频

不指定音频文件时，三个脚本都默认使用:
`whisper.cpp/samples/jfk.wav` (肯尼迪演讲片段)

## 输出内容

每个测试脚本会输出:
- 模型加载耗时
- 识别耗时 + 实时率 (x倍速)
- 检测到的语言及置信度
- 按时间段分段显示识别文本
- 完整识别文本

## 方案对比

| 维度 | OpenAI Whisper | Faster-Whisper | whisper.cpp |
|------|---------------|----------------|-------------|
| 速度 | ★★☆ | ★★★★ | ★★★★★ |
| 安装难度 | pip install | pip install | 下载二进制 |
| 内存占用 | 高 | 中 | 低 |
| 中文精度 | ★★★★ | ★★★★ | ★★★★ |
| GPU 支持 | CUDA | CUDA | CUDA/Metal/Vulkan |
| 当前项目状态 | Python 脚本测试 | Python 脚本测试 | 需要编译/下载二进制 |

## 当前代码使用的方案

DesktopPet 的 C# 代码使用 **Whisper.net** (NuGet 包)，底层基于 whisper.cpp 的 C++ 代码通过 .NET 绑定调用。
