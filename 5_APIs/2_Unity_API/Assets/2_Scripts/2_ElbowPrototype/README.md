# Elbow SIID · 三条件试跑版

本地分支 `study/three-feedback`。由 GitHub 1d0c3e2 与本机未提交的 Quest 3 steering 脚本整合而来。保留原文件夹名 QuestPro 以兼容已有场景。

## 先试路径

直接在浏览器打开仓库的 `Study/Preview.html`。在绿点停留 0.3 秒，沿线走到蓝点。可以跳转区块、选择路径、重试和导出 CSV。浏览器只模拟二维曲线，角度来自路径位置，反馈仅以区间百分比显示。两种反馈共用区间，显示的百分比不代表电流或痛感。鼠标数据不能用于研究分析。

## Unity 无输出试跑

1. 在有 Unity Editor 授权的机器上用 6000.0.46f1 打开 `5_APIs/2_Unity_API`，等待 Meta XR 和 OpenXR 依赖解析完成。用支持 Quest Link 的 Windows 主机和 Quest 3 试 VR。当前实验员面板依赖桌面 Game 视图，独立 APK 无法自行完成全部流程。
2. 点击 **eTactileKit → Quest Pro → Create Elbow Prototype Scene**。该菜单打开已有的 `Assets/1_Scenes/QuestPro_Elbow_Prototype.unity` 并补齐材质。检查 OVRManager 的 Body Tracking Fidelity。选中 **Elbow WiFi Prototype → Elbow Study Session**，设置 Participant Number，保留 **Dry Run** 勾选，保持刺激设备断开。进入 Play 后确认面板显示 DRY RUN。
3. Enter 或 Continue 依次通过欢迎、校准和姿态说明。试跑可跳过手臂校准，默认臂长 0.65 m。先做练习。站回绿色位置，把光标放到起点，起点变绿后沿管道移到蓝球。若要快速检查流程，Play 前可把 Practice Trials 设为 0，Reps Per Cell 设为 1。
4. 每个正式区块前用 Continue 推进说明和热身。干跑会跳过电刺激校准和参考脉冲。每块结束用另一只手柄摇杆或键盘方向键回答五个问题，每题都要左右操作一次，零分可按左键确认。扳机或 Enter 提交。休息可跳过。B、Esc 或 STOP 暂停，Resume 后从当前路径起点重做。
5. 试跑核对六个区块、两种宽度、问卷和日志。头显追踪无效时无法验证肘角和代偿。Wall / Free 由实验员按提示安排，系统不会物理限制移动。

## 正式排程和记录

- 仅屈肘。Baseline 无输出。Tactile 和 Painful 用同一电触觉接口，不启动手柄振动。两者按同一角度区间线性变化，候选起点 45°、平台 60°，分别使用独立的个体感知端点。条件名表示实验意图，实际感受需单独验证。
- 每个姿态先练习 4 条。三组各 8 条，3 / 6 cm × 推 / 拉 × 2 次，块内打乱。两个反馈块各追加 2 条关闭输出的探针。共 48 条正式、8 条练习、8 条探针。每 6 人切换起始姿态，12 种排程在 24 人中各出现两次。
- 记录强度、疼痛、不愉快、运动担忧和疲劳。Editor 下见工程根目录 ElbowLogs 的 study_*_frames、trials、questionnaire 和 events CSV。试跑文件含 DRY，trials 另标 dry_run。max_step_back_m 由头显位移估算，无法单独区分躯干移动与迈步。dose 是指令值随时间的积分，非实测电荷。
- 在仓库根目录运行 `python3 Study/baseline.py`，或追加单个 trials CSV 路径。按同一场次、参与者、姿态、宽度和方向对齐 baseline，排除练习、探针和未完成路径，输出 *_baseline.csv。差值为条件均值减基线均值，耗时和平均偏差另算百分比。基线缺失或分母为零时相应结果留空。超时需另行分析。
- 本版未在 Unity Editor、Quest 或刺激设备上验证。默认锁定输出。真实人体实验前须完成伦理审批、知情同意、硬件台架和停止机制验证、个体感知校准及追踪验证。未验证的设备参数不能作为人体使用依据。原场景的全电极选项已关闭，研究模式使用指定通道列表。不得从预览推断刺激有效性或安全性。
