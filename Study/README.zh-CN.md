# 肘部 Steering 实验（Quest 3 + eTactileKit）

这是一个 VR 实验平台，用来测量肘部电触觉不适如何改变 steering 动作。参与者用右臂控制光标沿 3D 管道移动，eTactileKit 板子根据肘关节屈曲角度输出电流。Unity 应用在 Meta Quest 3 上独立运行，实验员在同一网络的 Windows 或 Mac 电脑上用浏览器控制台操作。

这是研究原型，还没有在真人身上验证过输出。给任何人接电极之前，先读下面的[安全](#安全)。英文版见 [README.md](README.md)。

## 研究目的

受伤或疲劳的关节会带来不适，限制人的动作，也就限制了可用的界面。本研究用电触觉刺激模拟这种不适，检验它是否改变受限手臂运动的速度和精度。任务选用 steering（Accot 和 Zhai，1997），因为它把难度明确量化。运动时间随难度指数 ID = A / W 线性增长，A 是路径长度，W 是管宽。

## 参与者做什么

每个区块有 8 条 steering 路径。路径是从起点球到目标球的 S 形曲线，方向为推出或拉回。参与者让白色光标留在圆形管道内，尽量又快又准地完成。

| 因素 | 水平 |
|---|---|
| 站姿 | Wall（背靠墙）、Free（可以迈步） |
| 反馈 | Baseline（无输出）、Tactile（非疼痛触感）、Painful（不适） |
| 管宽 | 3、4.5、6、9 cm（0.6 m 路径时 ID 约 20、13、10、6.5） |
| 方向 | 推、拉 |

站姿 × 反馈共 6 个区块。区块顺序按 Williams 设计（6 行，由参与者编号决定），起始站姿每 6 人交替一次。刺激从肘屈曲 45° 开始渐入，60° 起保持。Tactile 和 Painful 区块后半段随机插入 2 条不提示的 probe 路径，板子不输出，用来区分预期和刺激本身。每个区块后参与者在头显内填问卷（捏合或手柄射线）。

0 号参与者是 pilot，会载入已存的标定值。

## 数据

每次实验在头显和控制台电脑上各写四个 CSV（电脑端在 `Study/Mac/Sessions/`，已被 git 忽略）。

| 文件 | 内容 |
|---|---|
| `*_trials.csv` | 每条路径一行，含 `path_length_m` 和 `steering_id` |
| `*_frames.csv` | 每帧的光标、肘角和刺激 |
| `*_events.csv` | 阶段切换、停止、重连 |
| `*_questionnaire.csv` | 区块问卷答案 |

偏差是光标到路径中心线的 3D 距离。偏差不超过 W / 2 时光标在管内。

## 环境要求

- 开启开发者模式和 USB 调试的 Meta Quest 3
- Unity 6000.0.46f1 及 Android Build Support（仅重新构建时需要）
- 接入实验室 Wi-Fi 的 eTactileKit 板子 604FE0（UDP 发现 8888，控制 TCP 8080）
- 装有 Python 3 的 Windows 或 macOS（只用标准库）
- 头显和电脑在允许 TCP 47931 的同一网络

## 快速开始（Windows）

脚本都在 `Study/Mac/`。

1. `Build.bat` 用 Unity 批处理模式构建 `Quest3-SIID.apk`。已有 APK 可跳过。
2. `Install.bat` 通过 adb 把 APK 装到已连接的 Quest。
3. 戴上头显，启动 **Quest 3 Elbow Study**，启动画面显示头显 IP。
4. `Start.bat` 启动控制台并在浏览器打开。
5. 输入头显 IP，按 Enter 连接，填参与者编号，按 Enter 开始。

macOS 使用 `Setup.command`、`Build.command`、`Install.command`、`Start.command`。

## 控制台按键

| 按键 | 作用 |
|---|---|
| Esc | 全部停止 |
| Enter | 连接、开始或继续 |
| Space | 开始下一条路径（手动开始模式） |
| A | 切换手动或自动开始路径 |
| R | 停止后恢复 |
| 1 / 2 / 3 | 标定步骤（手臂、范围、强度） |
| K | 重连并重新测量 |
| C | 标定当前强度 |
| 上 / 下 | 调整当前强度 |
| D | 导出数据 |

## 板子台架测试

`Study/BoardTest.bat` 运行 `Study/board_test.py`，这是一个独立终端工具，通过 Wi-Fi 与板子 604FE0 通信。它从 0 起步，电流上限 450，可驱动全部 32 个电极或单个电极。`python Study/board_test.py --check` 只连接和配置，不输出。

## 安全

- 对人使用电触觉刺激需要伦理审批和知情同意。
- 接触皮肤前先在台架上测试板子。不要把电极放在胸口、头部或颈部，也不要用于体内有植入设备的人。
- 应用和 `board_test.py` 都把电流限制在 450。
- 用控制台的 Esc 或右手柄 B 键停止。手柄停止不依赖网络。不要把无线停止当作硬件急停。
- 头显没有配对码，只接受启动后第一台连接的电脑。在共用网络上运行前要加回配对码。
- pilot 默认强度是在一次实验中设定的，每位参与者都需要重新标定。

## 目录

```
Study/
  Mac/              控制台（console.py, index.html）、构建和安装脚本、板子状态
  board_test.py     板子台架工具
  baseline.py       trials CSV 的个人基线对比
  Introduction.md   论文引言草稿（英文）
  Introduction.zh-CN.md  论文引言草稿（中文）
5_APIs/2_Unity_API/Assets/2_Scripts/2_ElbowPrototype/
  ElbowStudySession.cs   实验流程、区块、路径、记录
  MacStudyPanel.cs       头显面板和控制台命令
  QuestStudyLink.cs      与控制台的签名 TCP 链接
  VrQuestionnaire.cs     头显内问卷
  ElbowHumanoidAvatar.cs 手臂和手柄显示
```

## 参考文献

Accot, J. and Zhai, S. (1997). Beyond Fitts' law: models for trajectory-based HCI tasks. CHI '97, 295-302.
