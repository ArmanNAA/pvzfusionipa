究极加特林娘 · Unity 原生骨骼动画

将 UltimateGatlingGirlPrefab 拖入场景即可播放。预制体使用 Animator、Transform 骨骼、SkinnedMeshRenderer 和 Unity 2D Animation 的四组 IK。根骨位于脚底，角色默认向右。使用 Resources.Load<GameObject>("UltimateGatlingGirl/UltimateGatlingGirlPrefab") 读取资源。

动画文件位于 Animation 子目录。Animator 默认进入 idle，walk、run 和 run_shoot 为原地循环。调用方负责移动和朝向。默认缩放与播放速度下，走速约 0.39、跑速约 1.57 世界单位/秒。

idle       2.10 秒 · 直立待机，含呼吸和眨眼
walk       1.02 秒 · 双手持枪，两步一循环
run        0.63 秒 · 前倾跑步，含屈膝落地、蹬地与腾空
shoot      0.56 秒 · 收肩屈膝、抬枪、三连发和回稳
run_shoot  0.63 秒 · 与跑步保持同步的步态，含四次开火
hit        0.38 秒 · 单次受击回弹

使用 Animator.Play 或 CrossFadeInFixedTime 切换状态。由 run 混合到 run_shoot 时，传入当前跑步 normalizedTime 的小数部分乘 0.63 作为目标时间偏移。Animator.SetTrigger("shoot") 进入站射，shoot 和 hit 播放结束后回到 idle。

开火由 Unity AnimationEvent 调用同一物体上的 AnimShoot。站射在 0.135、0.260、0.385 秒开火，跑射在 0.050、0.200、0.350、0.500 秒开火。枪口挂点为 root/hips/chest/gun/muzzle_surface/muzzle。弹体、位移和伤害由游戏逻辑驱动。

冷绿 2048×2048 图集通过原生蒙皮网格渲染。颈部上沿绑定头骨，下沿绑定衣领，旧颈口的重叠轮廓已从躯干网格裁掉。手脚目标由 Unity 2D IK 在动作播放和混合时求解。发梢、马尾、裙摆和吊带的形变烘焙进了动画关键帧。
