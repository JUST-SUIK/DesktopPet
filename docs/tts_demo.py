"""Windows TTS 演示脚本"""
import pyttsx3

engine = pyttsx3.init()
engine.setProperty('rate', 150)  # 语速
engine.setProperty('volume', 1.0)  # 音量

# 播放示例
engine.say("主人，你已经玩了两个小时游戏了，该去学习了！")
engine.runAndWait()
