# 首关遗迹布景与机关交接

基于主线 `868a72b`，使用 Unity `6000.6.4f1`。从 [L001_KayKitPreview](../../Assets/Scenes/L001_KayKitPreview.unity) 进入 Play Mode 可以看到下图。正式首关 [L001_Whitebox](../../Assets/Scenes/L001_Whitebox.unity) 使用同一个补给道具预制体。

![首关实机截图，展示出生平台和工坊的道具，以及踏板踩下前后的状态](first-level-props.jpg)

## 这次交付

| 内容 | 玩家能看到或操作的变化 |
| --- | --- |
| 首关布景 | 在出生平台、踏板庭院、转换装置旁和终点摆入 16 件道具。9 件大型箱桶固定，7 件小箱、小桶和绿瓶可被推开或撞倒。主动重开会让小道具归位。 |
| 路线与设施 | 用旗柱、转换盘、检查点灯、终点拱门和路标区分各处功能。出生点与检查点装饰有实体碰撞。形态测试场的出生点与转换装置相距 3.2 米，转换装置装饰允许大型形态穿过。新增三种多面体保留可玩的占位外观，正式美术待制作。 |
| 开门踏板 | 踏板长宽在上一版基础上各缩小 20%，底座约 1.14 × 0.96 米，判定区同步缩小。常态抬起 6°，踩下后踏面放平、侧边点亮并开门。 |
| 塌陷与再生 | 塌陷石板按独立踩压计数，前两次裂纹逐步加深，第三次碎裂并掉落碎石。再生石桥分五段，从进入的一端依次消失，反向过桥时顺序反转；最后一段消失 2.8 秒后整桥恢复。 |
| 摆锤与镜头 | 加大摆锤，最大摆角 78°，完整周期 6 秒。按住 Q/E 绕角色观察，松开保留角度，点按 C 回到当前朝向正后方。W/S、A/D 仍按角色朝向操作，转换装置内按 F 切换形态。 |

## 队友从哪里接手

- 调整道具位置、质量和碰撞体时，编辑共享的 [L001 Supplies](../../Assets/Prefabs/L001%20Supplies.prefab)。首关地面和小道具分别使用独立摩擦材质，轻物件才能在石面上被推开。
- 调整踏板、摆锤或再生时间时，分别编辑 [PressurePlate](../../Assets/Prefabs/Gameplay/PressurePlate.prefab)、[Pendulum](../../Assets/Prefabs/Gameplay/Pendulum.prefab) 和 [ReappearingBlock](../../Assets/Prefabs/Gameplay/ReappearingBlock.prefab)。关卡编译器可识别再生桥并检查它在机关组中的归属。
- 在 [Form_Test](../../Assets/Scenes/Form_Test.unity) 检查出生、变形和镜头，在 [Trap_Test](../../Assets/Scenes/Trap_Test.unity) 检查三次踩压、石桥双向通行和摆锤，在 [KeyDoor_Test](../../Assets/Scenes/KeyDoor_Test.unity) 查看钥匙和门的美术。

## 验证记录

首关正式场景与美术预览共通过 38 项 Unity Play Mode 检查。逐件验证了七个轻道具与玩家的真实碰撞、固定大桶阻挡、道具重开归位、踏板触发边界和开门反馈，以及 Q/E 环视后的 C 键回正。出生平台的小木箱在该测试中被推开约 1.69 米。

此前的分阶段实测还覆盖了塌陷石板的裂纹与碎石下落、再生桥正反向通行与延时恢复、摆锤周期，以及最大形态在转换装置内切换和重生。本次交付为 Unity 工程，验证范围为编辑器 Play Mode。
