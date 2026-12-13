# 《崩溃：政治模拟器》简体中文汉化补丁

**[下载 Windows 安装程序（.exe）](https://github.com/lingjieheti/collapse-political-simulator-zh-cn/releases/latest/download/collapse-political-simulator-zh-cn-Setup.exe)**

退出游戏，双击安装程序。它会自动找到 Steam 游戏目录，点击 **安装汉化** 即可。从 Steam 启动后，在设置中选择 **简体中文**。若已启用其他翻译模组，请在游戏内停用后重启。

首次安装如缺少社区翻译底包，请保持 Steam 已登录，安装器会请求 Steam 下载。也可手动选择目录。游戏更新后，可点 **核验汉化** 检查当前安装。需要恢复原版时，点击 **还原原版**。

**v1.3.26** 修正教育部取缔政党媒体时的目标。新闻标题和实际停办的媒体都对应被查禁的党，旧存档里等待结算的禁令也会按原目标执行。[更新说明](games/collapse/COMMUNITY-1.3.26.md)。

**v1.3.25.1** 安装器启动时直接读取 Steam 清单，支持拖入目录、按 Ctrl+V 粘贴路径、按 F5 重新检测。加大倍率开关和数值框，显示当前启停状态及有效范围。支持从上一版升级。

适配 Steam Windows x64 构建 **24949409**。v1.3.25 在选后组阁的预算阶段加入「贿赂争取部门」。已有存档可以继续使用。安装包包含可选玩家收益倍率、多党贿赂和「禁止其他政党立法」开关。[组阁功能说明](games/collapse/COMMUNITY-1.3.25.md) · [教育改革预览](games/collapse/COMMUNITY-1.3.16.md) · [玩家收益加成](games/collapse/COMMUNITY-1.3.11.md) · [议会贿赂](games/collapse/COMMUNITY-1.3.15.md)

[派系页修复前后对照](docs/faction-layout.webp) · [结局页](docs/ending-tabs.webp) · [法律表决](docs/voting-layout.webp) · [游玩与表决测试](games/collapse/COMMUNITY-1.3.0.md) · [外交页](docs/diplomacy-layout.webp) · [人物效果](docs/personality-effects.webp) · [西方基金会说明](docs/foundation-policy.webp) · [顶部悬停提示](docs/hover-tooltips.webp) · [党派与剧本首行对照](docs/party-description.webp) · [存档界面](docs/save-names.webp) · [设置页](docs/settings-zh.webp) · [补丁来源](games/collapse/README.md)

<details>
<summary>从源码构建安装程序</summary>

在 Windows x64 和 Python 3.12 环境中运行：

```powershell
py -3.12 tools/build_setup.py
```

生成的独立 EXE 与 SHA-256 校验文件保存在 `dist` 目录。构建器从 Python.org 获取固定哈希的 Windows 嵌入式运行时。玩家直接使用上方的安装程序。

</details>
