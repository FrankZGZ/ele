# 引言（草稿 — UIST 叙事版，中文对照）

暂定标题：面向 XR 情境性上肢损伤评估的可编程运动依赖型不适系统。

文中未陈述本研究的任何实验结果。英文版见 [Introduction.md](Introduction.md)。

---

人们使用空间界面时，身体很少始终处于理想状态。肘部酸痛、肩部疲劳或轻微关节拉伤，都会改变手臂能伸多远、动多稳、控多准。HCI 将这类由情境或暂时身体状态而非永久残障引起的限制称为情境性损伤（situationally induced impairments and disabilities）[Sears et al. 2003]。在 XR 中，这类限制尤为突出：空中指向与直接操控常常把上肢推向活动范围边缘，且用户无法像在桌面交互中那样倚靠支撑；然而现有的空间 UI 工具包与评估流程仍默认操作者处于无痛、无受限状态。

要设计并评估能应对身体不适的 XR 界面，需要一种实用手段在真实交互中复现“随动作变化”的受限状态。直接招募临床伤痛参与者既耗时又存在高度个体差异，且真实疼痛无法在单次会话中按需开关，难以做受控组内对比。传统物理替代方案（如手腕负重或机械束缚带）只能静态限制动作、增加额外惯性，无法在特定关节角度精准触发。电触觉刺激提供了新的可能：当它与关节运动学形成闭环时，可以在不增加机械负担的前提下，产生分级、可重复且可瞬时撤销的不适感。已有疼痛条件反射研究将电刺激与手臂动作绑定，用于观察简单伸手任务中的恐惧习得 [Meulders et al. 2011]，但 HCI 领域仍缺少一套开放、无线的 XR 系统，将无标记关节追踪、个体化感知标定、安全互锁与连续高精度任务评估整合在一起。

为了验证可编程不适系统诱发的是结构化、与界面设计相关的运动退化（而非无规律的注意力干扰），我们将其与 3D 路径 steering 任务结合。依据 Steering Law，运动时间与难度指数（路径长度除以管宽）呈线性关系，从而可将效应拆分为整体基础速度的变化与难度斜率的变化 [Accot and Zhai 1997]。既往 VR 中的 3D steering 研究考察了管道方向、曲率与力反馈的影响 [Liu et al. 2011]，但尚未操控手臂的身体舒适状态，也未检验全身姿态自由度如何代偿局部关节受限。

本文提出一套开放、独立运行的 XR 系统，用于诱发并诊断运动依赖型上肢不适。系统将 Meta Quest 3 机内身体追踪、基于 eTactileKit [Perera et al. 2025] 的无线电触觉刺激板以及零第三方依赖的浏览器实验员控制台结合在一起。低延迟滤波管线（中值去毛刺 + One Euro 滤波）将实时肘屈曲角映射至个体化、带迟滞稳定的刺激曲线（45° 起步、60° 平台），并配备软件电流上限、漂移校验参考脉冲、安全急停互锁以及帧级/试次级/事件级同步日志。为验证系统并刻画不适如何改变连续 3D 交互，我们开展了一项受控 VR steering 验证实验：在 4 种管宽与推/拉 2 个方向上，交叉 2 种站姿（背靠墙 vs. 自由迈步）与 3 种反馈条件（无输出、非疼痛触觉提示、个体化标定的不适）。在刺激区块后半段随机插入的不提示 probe 试次会实时关闭输出，从而将“预期刺激”的影响与“实际刺激”的影响解耦。

我们在全文中将所诱发的感觉定义为受控“不适”而非“临床疼痛”：电刺激在此作为可编程、可逆的工程研究工具，本研究不对临床疼痛机制做任何论断。

本文做出以下三项贡献：

1. **系统与评估平台。** 一套开放的独立式 XR 平台，耦合无标记头显身体追踪、无线电触觉驱动、个体化标定与防漂移校验、安全互锁及浏览器控制台，并配套自动化的 Steering Law 回归与空间暴露分析工具。
2. **技术与运动学验证。** 对系统端到端追踪、滤波与刺激时序进行技术表征，并通过受控实验量化运动依赖型不适如何改变 3D steering 的运动时间、精度、难度斜率以及全身姿态代偿（靠墙受限 vs. 自由站姿）。
3. **预期与刺激的解耦分析。** 通过后半段随机插入的 probe 试次分析，在连续精度受限的 XR 运动中分离出“预期不适”引起的提前运动适应与实际电刺激效应。

后文回顾情境性损伤、电触觉接口与 3D steering 相关工作，阐述系统架构、安全设计与技术表征，报告验证实验与结果，并讨论对不适感知与自适应 XR 界面的设计启示。

---

参考文献

- Accot, J., & Zhai, S. (1997). Beyond Fitts' law: Models for trajectory-based HCI tasks. *Proceedings of CHI '97*, 295–302.
- Liu, L., van Liere, R., & Kruszyński, K. J. (2011). Modeling the effect of force feedback for 3D steering tasks. *Joint Virtual Reality Conference of EuroVR - EGVE 2011*, 31–38.
- Meulders, A., Vansteenwegen, D., & Vlaeyen, J. W. S. (2011). The acquisition of fear of movement-related pain and associative learning: A novel pain-relevant human fear conditioning paradigm. *Pain*, 152(11), 2460–2469.
- Perera, P. B., Pushpakumara, R. M., Kajimoto, H., Jingu, A., Steimle, J., & Withana, A. (2025). eTactileKit: A toolkit for design exploration and rapid prototyping of electro-tactile interfaces. *Proceedings of UIST '25*, 1–17. https://doi.org/10.1145/3746059.3747796
- Sears, A., Lin, M., Jacko, J., & Xiao, Y. (2003). When computers fade: Pervasive computing and situationally-induced impairments and disabilities. *Proceedings of HCI International 2003*, Vol. 2, Lawrence Erlbaum Associates, 1298–1302.
