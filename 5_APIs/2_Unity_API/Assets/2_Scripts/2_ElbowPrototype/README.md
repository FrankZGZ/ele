# Quest 3 环套杆实验

[实验设计、计时、问卷与数据字典](../../../../../Study/README.zh-CN.md) · [Mac 操作指南](../../../../../Study/Mac/README.md) · [中文引言](../../../../../Study/Introduction.zh-CN.md)

原有 QuestPro 文件名保留以兼容场景。提交的场景默认锁定输出。先断开设备，用 Dry Run 验证流程。

- SteeringProtocol.cs 管理 25 cm 直杆、4 cm 净宽、每块推拉各 6 次的排程、截面计时和空间分段。
- SteeringTrack.cs 绘制直径 1 cm 的杆、内径 5 cm 的环和两个引导圈。环面朝向固定，环心跟随手柄，不吸附。
- ElbowStudySession.cs 负责每种站姿的空间锚点、6 块共 72 条正式试次、8 条练习、问卷和日志。
- QuestProElbowPrototype.cs 提供身体追踪样本、反馈指令记录和控制状态。VrQuestionnaire.cs 是头显英文题目的唯一来源。
- Editor/SteeringChecks.cs 提供无设备验证。在 Unity 中选择 eTactileKit → Quest 3 → Check steering protocol。

Editor 日志目录为工程根目录的 ElbowLogs。独立头显应用的四份实验日志同步到 Study/Mac/Sessions。两种模式的无输出试跑文件均含 DRY。
