# When Does Elbow Discomfort Limit 3D Steering? The Role of Postural Freedom in XR

[中文稿](Introduction.zh-CN.md) · [Planned protocol](README.md)

## Introduction

Imagine pulling a virtual component toward you along a narrow guide rail. As the component approaches your chest, you can bend your elbow further or shift your upper body back. Now imagine repeating the movement with your back against a wall. The rail has the same length and clearance, yet one way of completing the movement has become harder to use. If bending your elbow feels uncomfortable, will that difference in available space show up in how you move, how well you steer, or both?

This distinction matters for the study of situationally induced impairments and disabilities (SIIDs) in extended reality (XR). A restriction in how someone can move and a difficulty completing a particular activity are distinct outcomes [1]. A user may change their posture and still finish a task on time. An evaluation based on completion time alone could miss that adjustment. Conversely, a change in posture tells us little about whether the user lost precision. For a designer deciding where an interaction can be used, the question is under what spatial conditions a local constraint on movement carries a measurable task cost.

Recent work offers two complementary ways to approach this question. Li et al. estimated how carrying a load and walking jointly affect pointing and text entry in mixed reality [2]. Their WICE model further shows why the location of a load matters when estimating shoulder fatigue during mid-air interaction [3]. These studies motivate examining the interaction between a bodily constraint and its context. In our case, the user can change the movement that gives rise to the sensation. Shifting the shoulder back can change elbow flexion while the hand follows the same world-fixed path. The freedom to make that adjustment is a property of the space in which the interface is used.

We use 3D steering to hold the required cursor movement constant while varying the space available to the user. For a straight tunnel of length *A* and constant available width *W*, the steering law expresses nominal difficulty as *A/W* [4]. Recent work distinguishes steering a ball through a tunnel from moving a ring along a wire [5] and estimates effective steering parameters from trajectory variation [6]. Comparisons of human and simulated steering also illustrate the value of examining trajectory shape alongside movement time [7]. Here we pair the cursor trajectory with movements of the elbow, shoulder, and head. Reversing travel along the same path provides a useful check. The part closest to the body comes first during a push and last during a pull. A change concentrated there in both directions would warrant a different interpretation from a change concentrated at movement onset.

We will study participants steering a ball through a 25 cm virtual tunnel on a Quest 3. In one stance they may reposition freely. In the other they keep their back against a wall. We use existing eTactileKit hardware [8] to deliver feedback contingent on elbow flexion. Each stance includes a baseline without output, a tactile condition, and a condition intended to elicit discomfort. We will measure perceived strength, unpleasantness, peak pain, movement-related worry, and current arm fatigue separately. These reports will help establish how participants experienced each condition. The two active conditions may also differ in intensity and salience, which limits any attribution to discomfort alone. The manipulation concerns a movement-linked sensation and makes no assumption of equivalence to an elbow injury.

We ask three questions.

1. **Task performance.** How do the three feedback conditions affect movement time, time outside the tunnel, and completion?
2. **Postural freedom.** Is the difference between the discomfort and tactile conditions larger against a wall than in free standing? How do changes in elbow flexion and backward head and shoulder displacement accompany that difference?
3. **Precision and location.** Does this pattern vary across 2, 4, and 8 cm of available width, and do changes occur near the body in both directions of travel?

The primary comparison is the discomfort–tactile difference in movement time against the wall minus the same difference in free standing. We will interpret this contrast alongside accuracy and completion, then use the movement traces to examine how participants achieved those outcomes. Holding length fixed lets us vary precision demands without extending the required reach. This design can identify when the same virtual rail carries different performance costs across physical spaces and when a similar cursor trajectory conceals a change in how the body moves.

## References

1. Li et al. [A Survey on Situational Impairments Research in Mixed Reality](https://tinghui-li.com/assets/pdf/arxiv26-survey.pdf#page=3). 2026 preprint, §2.1.1.
2. Li et al. [Estimating the Effects of Encumbrance and Walking on Mixed Reality Interaction](https://doi.org/10.1145/3706598.3713492). CHI 2025.
3. Li et al. [Weight-Induced Consumed Endurance (WICE)](https://doi.org/10.1145/3746059.3747745). UIST 2025.
4. Accot and Zhai. [Beyond Fitts’ Law](https://chi1997.acm.org/proceedings/paper/ja.html). CHI 1997.
5. Amini et al. [Tunnels vs. Wires](https://mrezaamini.github.io/papers/vrst25-tunnels.pdf#page=5). VRST 2025, Fig. 2c and §4.
6. Amini et al. [Improving the Steering Law Throughput Calculation by Defining Effective Parameters for 3D Virtual Environments](https://mrezaamini.github.io/papers/chi26-steeringTP.pdf#page=5). CHI 2026, §§4.3–4.4.
7. Selder et al. [Do Simulated Users Steer Like Humans?](https://doi.org/10.1145/3830398.3830528). UIST 2026.
8. Perera et al. [eTactileKit](https://doi.org/10.1145/3746059.3747796). UIST 2025.
