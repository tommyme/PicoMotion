# PicoMotion 1.2

适用于 Windows 上的 Beat Saber 1.40.8。依赖版本见 manifest.json。构建前检查 build.ps1 中的游戏目录和 .NET SDK 8.0.302 路径。将编译出的 PicoMotion.dll 放入 Plugins。面捕需要外部 PICO 数据源。使用 SteamVR 备用通道时将编译出的 PoseReader.exe 和另行取得的 libopenvr_api_64.dll 放入 UserData/PicoLegs。OpenVR 和 pyopenvr 的许可见各自的 LICENSE.txt 文件。

仅对 Jaw 和 Mouth 表情做自适应平滑，抑制静止时的微小波动。大动作优先使用原响应速度。眼睛、身体和原有的校准参数保持不变。TestLips.cs 使用合成信号验证小幅波动和瞬态响应，不能代表全部真实表情。

适用本机 BSManager 1.40.8 和 Custom Avatars，合并替代 PicoLegs、PicoFace。仅启用 PicoMotion.dll，保留 UserData/PicoLegs 里的 SteamVR 读取辅助程序。退出游戏后可移出 PicoMotion.dll，再将原两份 DLL 移回 Plugins 回滚。

单人选歌 → Mods → PicoMotion。Face Live 表示收到本机 PICO 表情包并匹配到模型表情，Blink L / R、Jaw 为处理后的目标百分比。Body 显示输入来源，Waist、L foot、R foot 显示插件实际接管的关节，非硬件电量或无线连接指示。Knee 为 PICO 侧髋膝踝夹角，180° 表示伸直。Auto IK 表示没有有效膝盖输入，保留原有解算。

Calibrate face 用于重新设置，默认左眼 0.60、右眼 0.67、张嘴 1.8 倍。按提示自然睁眼、单闭左眼、单闭右眼、张口。每步保持约一秒，出现 Captured 后可放松，再按 Next，没有倒计时。最后预览并按 Save 才保存到 UserData/PicoMotion.json。Cancel 或离开页面取消。点 Reset Default 后再按 Confirm Reset 恢复默认。

PICO XR 优先。身体追踪先在头显里校准。若状态 Waiting，检查头显的追踪器、人体校准和串流。SteamVR 备选通道只提供腰脚。膝盖方向按实时输入引导，角度仍受角色骨长、腰脚目标和 Custom Avatars 校准约束。面捕从本机环回端口读取，不需要上传。

在源码目录运行 build.ps1 编译。诊断启动参数 --pico-face-check --pico-legs-check 会把表情强度、关节位置和耗时写入游戏本地日志，常规启动不启用这些采样。



## 许可

本项目原创部分采用 [MIT + NO ANTHROPIC (MITNA-1.0)](LICENSE)，限制 Anthropic 及许可中列明的相关方和用途。第三方组件沿用各自许可。[许可原文来源](https://github.com/Learnmore-smart/mitna)。
