# Room to Move? How Postural Freedom Shapes XR Interaction Under Movement-Contingent Discomfort

[Short paper draft](ShortPaper.md) · [中文稿](Introduction.zh-CN.md) · [Protocol, measures and analysis](README.md)

*Short paper draft for a planned study. No participant results are reported.*

## Introduction

An XR designer tests a virtual drawer in an open room. A user pulls it toward their body quickly and accurately. Would the same interaction work equally well with a wall behind them? The drawer travels the same distance in both settings. In the open room, however, the user can move their shoulder back as the handle approaches, reducing how far they bend their elbow. A timing chart alone cannot tell the designer whether that freedom mattered.

Research on situationally induced impairments and disabilities distinguishes a limitation in bodily function from difficulty performing an activity [1]. In mixed reality, researchers have estimated how walking and carrying objects affect input performance [2] and how the placement of a load affects shoulder fatigue [3]. Movement research also shows that people can change how they coordinate the arm and shoulder when avoiding discomfort across competing constraints [4]. For an XR designer, an open question is when a user's ability to make these adjustments affects the performance of an otherwise unchanged control.

We examine this question with a world-fixed ring-and-wire task adapted from prior work on 3D steering [5, 6]. Participants move a ring along a 25 cm wire with 4 cm of diametral clearance. They can reposition freely in one stance and maintain back contact with a wall in the other. We use eTactileKit [7] to vary feedback with elbow flexion. Each stance includes no output, ordinary tactile feedback, and feedback calibrated to elicit discomfort. The two active conditions can also differ in perceived strength and salience. We collect separate sensation and unpleasantness ratings to aid interpretation. The manipulation lets us study movement-linked feedback without assuming that it reproduces an elbow injury.

We ask two questions.

1. **Movement strategy.** At matched locations on the wire, how do elbow flexion and head and shoulder displacement change between the two active feedback conditions when users can reposition freely?
2. **Interaction cost.** Does maintaining back contact change the movement-time difference between those conditions, and what happens to precision and completion?

We pair each trajectory with the participant's posture. The near half of the wire comes first during a push and last during a pull. Comparing the two directions helps distinguish a change near the body from one near movement onset. We also check when feedback commands begin, since they may occur at different points along each path.

The design question is whether testing a control in an open room can overlook a dependence on the user's freedom to reposition. We will estimate the difference between the two feedback conditions in each stance, compare those differences, and report movement strategies alongside performance. Evidence that performance is preserved will require a prespecified practical margin and sufficiently precise estimates.

## References

1. Li et al. [A Survey on Situational Impairments Research in Mixed Reality](https://tinghui-li.com/assets/pdf/arxiv26-survey.pdf#page=3). 2026 preprint, §2.1.1.
2. Li et al. [Estimating the Effects of Encumbrance and Walking on Mixed Reality Interaction](https://doi.org/10.1145/3706598.3713492). CHI 2025.
3. Li et al. [Weight-Induced Consumed Endurance (WICE)](https://doi.org/10.1145/3746059.3747745). UIST 2025.
4. Kühn et al. [Arm movement adaptation to concurrent pain constraints](https://doi.org/10.1038/s41598-021-86173-7). Scientific Reports 2021.
5. Amini et al. [Tunnels vs. Wires](https://mrezaamini.github.io/papers/vrst25-tunnels.pdf#page=5). VRST 2025, Fig. 2c and §4.
6. Amini et al. [Improving the Steering Law Throughput Calculation by Defining Effective Parameters for 3D Virtual Environments](https://mrezaamini.github.io/papers/chi26-steeringTP.pdf#page=5). CHI 2026, §§4.3–4.4.
7. Perera et al. [eTactileKit](https://doi.org/10.1145/3746059.3747796). UIST 2025.
