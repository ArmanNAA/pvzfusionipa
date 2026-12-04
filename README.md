<div align="center">

<img src="Assets/AppIcon1024.png" width="128" height="128" alt="PvZRH 4.2 iOS Icon" />

# 🌻 植物大战僵尸融合版 4.2 · iOS / iPadOS 完整移植版
### Plants vs. Zombies Fusion (PvZRH) 4.2 — iOS / iPadOS Port

<p>
  <img src="https://img.shields.io/badge/Unity-2022.3.62f1-000000?style=for-the-badge&logo=unity&logoColor=white" alt="Unity 2022.3.62f1" />
  <img src="https://img.shields.io/badge/Platform-iOS%20%2F%20iPadOS%2015.0%2B-007AFF?style=for-the-badge&logo=apple&logoColor=white" alt="iOS 15.0+" />
  <img src="https://img.shields.io/badge/Arch-arm64-4CAF50?style=for-the-badge" alt="arm64" />
  <img src="https://img.shields.io/badge/Display-120Hz%20ProMotion-FF6F00?style=for-the-badge" alt="120Hz ProMotion" />
  <img src="https://img.shields.io/badge/Offline%20AI-CoreML%20ViT--B%2F32-8E24AA?style=for-the-badge" alt="CoreML ViT-B/32" />
  <img src="https://img.shields.io/badge/Git%20LFS-167.6%20MB-F05032?style=for-the-badge&logo=git&logoColor=white" alt="Git LFS" />
  <a href="https://github.com/Wuchangchangchang/PvZRH-4.2-iOS/tree/v4.2-ios"><img src="https://img.shields.io/badge/Tag-v4.2--ios-2E7D32?style=for-the-badge" alt="Tag v4.2-ios" /></a>
</p>

<p>
  <a href="#zh-cn">🇨🇳 <b>中文文档</b></a>
  &nbsp;·&nbsp;
  <a href="#en">🇬🇧 <b>English</b></a>
  &nbsp;·&nbsp;
  <a href="#zh-quick-install">🚀 <b>快速安装 (中文)</b></a>
  &nbsp;·&nbsp;
  <a href="#en-quick-start">🚀 <b>Quick Start (EN)</b></a>
  &nbsp;·&nbsp;
  <a href="#zh-faq">❓ <b>常见问题 (FAQ)</b></a>
</p>

</div>

---

<a id="zh-cn"></a>

## 🇨🇳 中文文档

> [!NOTE]
> 本仓库为基于 **Unity `2022.3.62f1`** 构建的《植物大战僵尸融合版》（PvZRH）**4.2** iOS / iPadOS 原生移植工程（`bundleVersion 4.2.0`），包含完整的 4.2 游戏逻辑、平行时空独立场景（`level1.unity`）、资源与 iOS 端专属触控/渲染适配。

### ✨ 项目亮点与 4.2 内容总览

| 维度 | 完整内容与 iOS 专属适配详情 |
| :--- | :--- |
| **核心内容体量** | **784** 种植物（`762` 项图鉴词条）、**244** 种僵尸（含舞台巡演车 Boss 及 4.2 全新首领）、**231+** 种子弹、**970+** 条激活配方（含 `1,079` 条有向融合 + `29` 条装备合成），完整还原 PC 4.2 全量机制 |
| **全游戏模式** | **平行时空 (`NewPVZ` / `level1.unity` 35 关 + 独立战斗/解锁树/图鉴)**、**89** 关冒险模式（经典/二周目 NG+/雪地/夜间雪地/星辰/皮肤，支持零存档自由选关）、旅行/炼狱/诅咒/投资/旅行肉鸽（Travel Rogue）、深渊、经典塔防（进化/天赋树）、**41** 关生存与无尽、神枪手与**双人成行肉鸽射击（`203`）**、**诸神切瓜（`202`）** & 水果忍者 1/2、**核桃俄罗斯方块（`204`）**、自走棋（20 轮日程）、小/大/悬空/禅境花园、92 关我是僵尸（IZ）、EVE（斗蛐蛐 / 事不过三）、纯触控音游与制谱器、观星、抽卡、僵尸大战、我是僵王、向量战、祖玛、2048、宝石迷阵、拼图、刮刮乐、扫雷、台球/弹珠、象棋 |
| **iOS 性能与渲染** | 原生 **Metal** 着色器适配、**120Hz ProMotion** 高刷支持（可在游戏内切换 60 / 120 FPS）、iPadOS `UIScene` 全屏窗口生命周期桥接 |
| **离线神笔马良 AI** | 内置本地 **CoreML (`ViT_B32_Visual.mlmodelc`) + Vision** 图像识别管道，**无需连接任何 PC 后端即可离线手绘召唤植物** |
| **移动端操控与体验** | 完整适配 iPhone / iPad 触控手势、暂停菜单「保存关卡」、图鉴僵尸全身立绘、选卡界面支持同种植物二次半暗 `2×` 阳光选卡、多存档独立隔离 |

---

### 📋 环境准备（Prerequisites）

在开始编译与装机前，请确保你的 Mac 具备以下环境：

| 依赖项 | 最低 / 推荐要求 | 说明 |
| :--- | :--- | :--- |
| **操作系统** | macOS 13+（推荐 Apple Silicon） | 导出并编译 iOS Xcode 工程必须使用 macOS |
| **Xcode** | Xcode 15.0+ / 16.x | 需提前完成首次打开与 iOS SDK 组件安装 |
| **Unity** | **`2022.3.62f1`** | 安装时**必须勾选 `iOS Build Support` 模块** |
| **Git & Git LFS** | Git 2.30+ & **Git LFS** | 仓库内神笔马良权重文件 `weight.bin` 为 167.6 MB，必须用 LFS 拉取 |
| **Apple ID** | 个人免费 Apple ID 或付费开发者账号 | 免费账号可直接真机调试安装（有效期 7 天，到期重签不丢存档）；付费账号有效期 1 年 |
| **测试设备** | iPhone / iPad（**iOS / iPadOS 15.0+**, `arm64`） | 需准备 USB 数据线并开启设备的「开发者模式」 |

---

<a id="zh-quick-install"></a>

### 🚀 保姆级安装与部署教程

#### 第一步：安装 Git LFS 并克隆仓库

> [!IMPORTANT]
> 本仓库使用 **Git LFS** 仅托管唯一一个超过 100 MB 的核心模型权重文件：`Assets/StreamingAssets/MaLiang/ViT_B32_Visual.mlmodelc/weights/weight.bin`（**167.6 MB**）。
> 如果未安装或未初始化 `git-lfs` 就直接克隆，该文件只会是一个一百多字节的指针文本，导致神笔马良功能不可用！

1. 安装 Git LFS（如已安装可跳过）：

```bash
brew install git-lfs
git lfs install
```

2. 克隆仓库（或拉取指定版本标签 `v4.2-ios`）：

```bash
git clone https://github.com/Wuchangchangchang/PvZRH-4.2-iOS.git
cd PvZRH-4.2-iOS
```

3. 校验 LFS 大文件是否下载完整：

```bash
ls -lh Assets/StreamingAssets/MaLiang/ViT_B32_Visual.mlmodelc/weights/weight.bin
```

> 预期输出大小约为 **`168M`（`175,771,xxx` 字节）**。如果显示只有 ~130 字节，请执行 `git lfs pull` 补全下载。

---

#### 第二步：配置签名标识并导出 Xcode 工程

仓库已将个人标识符清理为通用占位符（`com.example.pvzrh` 与 `YOUR_APPLE_TEAM_ID`），提供**图形界面**与**命令行**两种导出方式，任选其一即可：

##### 方式 A：Unity 图形界面导出（推荐新手）

1. 打开 **Unity Hub** → 点击 **Add → Add project from disk**，选择克隆下来的 `PvZRH-4.2-iOS` 目录，并用 **`Unity 2022.3.62f1`** 打开。
   > 首次打开时因 `Library/` 未提交至仓库，Unity 需要几分钟重新导入约 **8.23 万个**工程文件（含 4.2 全量资产），请耐心等待导入完成。
2. 打开菜单 `File → Build Settings...`：
   - 在 `Platform` 列表中选中 **iOS**，如右下角不是当前平台，点击 **Switch Platform**。
   - 确认 `Scenes In Build` 中**同时已勾选 `Assets/Scenes/level0.unity`（主玩法）与 `Assets/Scenes/level1.unity`（平行时空 `NewPVZ`）**。
3. 点击左下角 **Player Settings...** → 展开 `iOS` 设置面板 → `Other Settings`：
   - 修改 **Bundle Identifier**：将占位符 `com.example.pvzrh` 改为你自己的全球唯一标识（例如 `com.yourname.pvzrh`）。
   - 找到 **Identification → Signing Team ID**：填入你自己的 Apple Team ID，或直接留空并在下一步 Xcode 中勾选自动签名。
4. 回到 `Build Settings` 窗口，点击 **Build**（或 **Build And Run**），新建一个导出文件夹（例如 `../XcodeExport_Evolution`）等待导出完成。

##### 方式 B：命令行自动化导出（推荐进阶 / CI）

仓库内置一键导出脚本 [IOSPortBuilder.cs](Assets/Editor/IOSPortBuilder.cs)，可自动打包 `level0.unity` + `level1.unity` 双场景，完成中文字体动态回退、AppIcon 生成、120Hz ProMotion 开关与 `Vision.framework` / `CoreML.framework` 链接。

通过环境变量传入你自己的参数并执行导出：

```bash
export PORT41_IOS_BUNDLE_ID="com.yourname.pvzrh"
export PORT41_IOS_TEAM_ID="YOUR_10_CHAR_TEAM_ID"
export PORT41_IOS_EXPORT_PATH="$PWD/../XcodeExport_Evolution"

/Applications/Unity/Hub/Editor/2022.3.62f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -buildTarget iOS \
  -projectPath "$PWD" \
  -executeMethod IOSPortBuilder.PerformIOSBuild \
  -logFile unity_export.log
```

---

#### 第三步：在 Xcode 中签名并安装到 iPhone / iPad

1. 用 Xcode 打开导出目录中的 **`Unity-iPhone.xcodeproj`**。
2. 在左侧项目导航栏点击根节点 **`Unity-iPhone`** → 选择 **`Unity-iPhone`** Target → 切换到 **`Signing & Capabilities`** 标签页：
   - 勾选 **Automatically manage signing**。
   - 在 **Team** 下拉框中选择你的 Apple ID 账号（如未登录，可在 `Xcode → Settings → Accounts` 添加 Apple ID）。
   - 确认 **Bundle Identifier** 与你在 Unity 中设置的一致且无冲突提示。
3. *(仅方式 A 手动导出需要核查；方式 B 已自动处理)*：
   - 选中 `UnityFramework` 和 `Unity-iPhone` Targets → `General → Frameworks, Libraries, and Embedded Content`，确认包含 **`Vision.framework`** 与 **`CoreML.framework`**。
   - 确认 `Info.plist` 中已添加 `CADisableMinimumFrameDurationOnPhone = YES`（用于开启 120Hz ProMotion）与 `UIRequiresFullScreen = YES`。
4. **连接并准备真机**：
   - 使用数据线将 iPhone / iPad 连接到 Mac，解锁设备并在弹窗中点击 **「信任此电脑」**。
   - 打开设备上的 **`设置 → 隐私与安全性 → 开发者模式`**，开启开关并按提示重启设备确认。
5. **编译并安装**：
   - 在 Xcode 顶部工具栏选中已连接的真机设备；建议点击 Scheme 编辑弹窗，将 `Run` 的 Build Configuration 切换为 **`ReleaseForRunning`**（或 `Release`，运行帧率显著高于 Debug）。
   - 按 **`⌘R`** 开始编译并自动安装到设备。
6. **首次启动信任证书（免费个人 Apple ID 必做）**：
   - 安装完成后若提示「未受信任的开发者」，前往设备的 **`设置 → 通用 → VPN与设备管理`** → 点击你的开发者 Apple ID → 选择 **「信任」**，即可正常启动游玩。
7. *(可选) 打包独立 `.ipa` 侧载 / 无损覆盖安装*：
   - 在 Xcode 中通过 `Product → Archive` 导出 `.ipa`，或命令行使用 `xcodebuild -configuration ReleaseForRunning -sdk iphoneos ARCHS=arm64 build` 编译后打包 `Payload/*.app` 为 `.ipa`，可使用 AltStore / SideStore / Sideloadly 或 Xcode / `xcrun devicectl device install app` 安装。
   - 使用**相同 Bundle Identifier** 覆盖安装时，iOS 沙盒 `Documents/` 下的所有游戏存档会完整保留。

---

#### 第四步：操作说明与存档提示

- **高帧率调节**：工程默认启用 iOS ProMotion 120Hz，可在游戏内设置界面在 **60 FPS / 120 FPS** 间自由切换。
- **神笔马良离线识图**：直接手绘召唤植物，所有推理完全在设备端 CoreML + Metal 上本地运行，无联网依赖。
- **关卡进度与存档**：暂停菜单支持「保存关卡」；游戏进度保存在 App 沙盒的 `Documents/` 目录中（如 `playerData.json`、`poolEndless.json`），支持多存档隔离，重签或更新前建议顺手备份。

---

<a id="zh-faq"></a>

### ❓ 常见问题排查（FAQ）

<details>
<summary><b>1. 神笔马良无法识别，或者 Xcode 打包提示找不到 CoreML 模型权重？</b></summary>

这通常是因为克隆时没有拉取 Git LFS 文件，导致 `Assets/StreamingAssets/MaLiang/ViT_B32_Visual.mlmodelc/weights/weight.bin` 只是一个 130 字节的指针文本。请在仓库根目录执行：
```bash
git lfs install
git lfs pull
ls -lh Assets/StreamingAssets/MaLiang/ViT_B32_Visual.mlmodelc/weights/weight.bin
```
确认文件大小为 ~168 MB 后重新导出 Xcode 工程即可。

</details>

<details>
<summary><b>2. Xcode 编译报错 <code>User Script Sandboxing</code> 或脚本权限失败？</b></summary>

在 Xcode 的 `Unity-iPhone` 项目 Build Settings 中搜索 **`User Script Sandboxing`**（`ENABLE_USER_SCRIPT_SANDBOXING`），将其设为 **`No`**，然后 `⌘B` 重新编译。命令行也可直接附加参数 `ENABLE_USER_SCRIPT_SANDBOXING=NO`。

</details>

<details>
<summary><b>3. 使用免费 Apple ID 安装 7 天后无法打开，会丢失存档吗？</b></summary>

**不会丢失存档。** 只要在过期后不要先卸载 App，而是使用**同一个 Apple ID 和同一个 Bundle Identifier** 在 Xcode 中直接重新 `⌘R` 覆盖安装（或用 AltStore / SideStore 续签），原有 `Documents/` 下的全部进度与存档都会完整保留。

</details>

<details>
<summary><b>4. 为什么首次用 Unity 打开项目会卡在导入资源界面几分钟？</b></summary>

为了保持仓库轻量，`.gitignore` 已按 Unity 标准排除了 `Library/`。首次打开时 Unity 需要本地重新导入约 8.23 万个工程文件并生成缓存与 Shader 变体，等待几分钟完成后，后续每次打开和增量编译都会非常快。

</details>

<details>
<summary><b>5. 如何对比 4.1 与 4.2 差异，或回溯 4.1 历史版本？</b></summary>

本仓库已完整保留 `v4.1-ios` 与 `v4.2-ios` 两个里程碑标签。可随时使用 `git diff v4.1-ios..v4.2-ios` 查看从 4.1 升级到 4.2 的全部变动，或通过 `git checkout v4.1-ios` 检出原 4.1 基线版本；原 `PvZRH-4.1-iOS` 地址亦由 GitHub 自动重定向至当前仓库。

</details>

---

<a id="en"></a>

## 🇬🇧 English Documentation

> [!NOTE]
> This repository is a complete **Unity `2022.3.62f1`** iOS / iPadOS port of **Plants vs. Zombies Fusion (PvZRH) 4.2** (`bundleVersion 4.2.0`), featuring full 4.2 gameplay parity, the standalone Parallel Universe scene (`level1.unity`), assets, and native Apple platform adaptations.

### ✨ Highlights & 4.2 Feature Overview

| Category | Details |
| :--- | :--- |
| **Complete 4.2 Content** | **784** Plants (`762` Almanac entries), **244** Zombies (including Stage Tour Car Boss & v4.2 bosses), **231+** Bullets, and **970+** active manifest Fusion Recipes (`1,079` directed fusion + `29` equipment recipes) with full PC 4.2 parity |
| **All Game Modes** | **Parallel Universe (`NewPVZ` / `level1.unity` 35 stages + custom combat/unlock tree/Almanac)**, **89** Adventure stages (Classic, NG+, Snow, Night Snow, Star, Skin, free stage select enabled), Travel / Odyssey / Purgatory / Cursed / Investment / Travel Rogue, Abyss, Classic Tower Defense (Evolution/Talent trees), **41** Survival stages, Endless, Gods Shooting & **Rogue Shooting Duo (`203`)**, **God Fruit Ninja (`202`)** & Fruit Ninja 1/2, **Walnut Tetris (`204`)**, AutoChess (20-round schedule), Small/Big/Hover/Zen Gardens, 92 I, Zombie stages, EVE (`NewEveData` / `recoverTimes`), Pure-Touch Rhythm + Chart Editor, Stargazing, DrawCards, Zombie Wars, I Am Zomboss, Vector War, Zuma, 2048, Bejeweled, Jigsaw, ScratchOff, Minesweeper, Billiards/Pinball, and Chess |
| **iOS Performance & Graphics** | Native **Metal** shader compatibility, **120Hz ProMotion** support (toggleable 60 / 120 FPS in-game), and iPadOS `UIScene` full-screen lifecycle bridge |
| **Offline MaLiang AI** | On-device **CoreML (`ViT_B32_Visual.mlmodelc`) + Vision** recognition pipeline — draw to summon plants completely offline with zero PC backend required |
| **Touch & UX Enhancements** | Full touch gesture support, mid-level Save in pause menu, full-body Zombie Almanac portraits, double-selection (`2×` sun cost) plant cards, and isolated multi-profile saves |

---

### 📋 Prerequisites

| Requirement | Version / Specification | Notes |
| :--- | :--- | :--- |
| **macOS** | macOS 13+ (Apple Silicon recommended) | Required to export and compile Xcode iOS builds |
| **Xcode** | Xcode 15.0+ / 16.x | Launch at least once to finish iOS SDK component installation |
| **Unity** | **`2022.3.62f1`** | Must include the **iOS Build Support** module |
| **Git & Git LFS** | Git 2.30+ & **Git LFS** | Required to fetch the 167.6 MB CoreML `weight.bin` file |
| **Apple ID** | Free personal Apple ID or Paid Developer Account | Free accounts work via Xcode/AltStore (7-day re-sign); paid accounts last 1 year |
| **Target Device** | iPhone / iPad (**iOS / iPadOS 15.0+**, `arm64`) | USB cable + **Developer Mode** enabled on device |

---

<a id="en-quick-start"></a>

### 🚀 Step-by-Step Build & Installation Guide

#### Step 1: Install Git LFS & Clone the Repository

> [!IMPORTANT]
> This repo tracks **one** file >100 MB with **Git LFS**: `Assets/StreamingAssets/MaLiang/ViT_B32_Visual.mlmodelc/weights/weight.bin` (**167.6 MB**).
> Always run `git lfs install` before cloning so you do not end up with a 130-byte LFS pointer file.

```bash
# 1. Install and initialize Git LFS
brew install git-lfs
git lfs install

# 2. Clone the repository
git clone https://github.com/Wuchangchangchang/PvZRH-4.2-iOS.git
cd PvZRH-4.2-iOS

# 3. Verify the CoreML weights downloaded properly (should show ~168M)
ls -lh Assets/StreamingAssets/MaLiang/ViT_B32_Visual.mlmodelc/weights/weight.bin
```

If `weight.bin` shows only ~130 bytes, run `git lfs pull`.

---

#### Step 2: Configure Signing Identifiers & Export the Xcode Project

Personal identifiers have been sanitized to generic placeholders (`com.example.pvzrh` and `YOUR_APPLE_TEAM_ID`). Choose **Option A (GUI)** or **Option B (CLI)**:

##### Option A: Unity Editor GUI (Recommended for Beginners)

1. Open **Unity Hub** → **Add → Add project from disk**, select `PvZRH-4.2-iOS`, and open it with **`Unity 2022.3.62f1`**.
   > First-time import takes a few minutes because `Library/` is excluded by `.gitignore` (~82,300 files).
2. Go to `File → Build Settings...`:
   - Select **iOS** under Platform and click **Switch Platform** if needed.
   - Verify **both `Assets/Scenes/level0.unity` and `Assets/Scenes/level1.unity` (Parallel Universe `NewPVZ`)** are checked in `Scenes In Build`.
3. Open **Player Settings... → iOS → Other Settings**:
   - Change **Bundle Identifier** from `com.example.pvzrh` to your own unique identifier (e.g., `com.yourname.pvzrh`).
   - Update **Signing Team ID** from `YOUR_APPLE_TEAM_ID` to your own Apple Team ID (or clear it and use Xcode automatic signing in Step 3).
4. Click **Build** in Build Settings and choose an export directory (e.g., `../XcodeExport_Evolution`).

##### Option B: Headless CLI Export (Recommended for Automation)

The built-in [IOSPortBuilder.cs](Assets/Editor/IOSPortBuilder.cs) script exports both `level0.unity` and `level1.unity`, configures dynamic CJK font fallbacks, AppIcon, `CADisableMinimumFrameDurationOnPhone` (120Hz ProMotion), and links `Vision.framework` + `CoreML.framework` automatically:

```bash
export PORT41_IOS_BUNDLE_ID="com.yourname.pvzrh"
export PORT41_IOS_TEAM_ID="YOUR_10_CHAR_TEAM_ID"
export PORT41_IOS_EXPORT_PATH="$PWD/../XcodeExport_Evolution"

/Applications/Unity/Hub/Editor/2022.3.62f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -buildTarget iOS \
  -projectPath "$PWD" \
  -executeMethod IOSPortBuilder.PerformIOSBuild \
  -logFile unity_export.log
```

---

#### Step 3: Sign & Deploy to iPhone / iPad via Xcode

1. Open **`Unity-iPhone.xcodeproj`** inside your exported Xcode folder.
2. Select the **`Unity-iPhone`** project → **`Unity-iPhone`** target → **`Signing & Capabilities`**:
   - Check **Automatically manage signing**.
   - Pick your Apple ID under **Team** (add your Apple ID in `Xcode → Settings → Accounts` if needed).
   - Ensure **Bundle Identifier** is unique to you.
3. *(Verify if exported via Option A; Option B configures these automatically)*:
   - Confirm **`Vision.framework`** and **`CoreML.framework`** are linked on `UnityFramework` / `Unity-iPhone`.
   - Confirm `Info.plist` has `CADisableMinimumFrameDurationOnPhone = YES` and `UIRequiresFullScreen = YES`.
4. **Prepare Your Device**:
   - Connect your iPhone / iPad via USB, unlock it, and tap **Trust This Computer**.
   - Enable **`Settings → Privacy & Security → Developer Mode`** on the device and reboot when prompted.
5. **Build & Run**:
   - Select your connected device in Xcode's destination bar, switch the Run build configuration in the Scheme editor to **`ReleaseForRunning`** (or `Release`) for full native performance, and press **`⌘R`**.
6. **Trust Developer Certificate (Free Apple ID)**:
   - Before the first launch on-device, go to **`Settings → General → VPN & Device Management`** → tap your Apple ID → **Trust**.
7. *(Optional) `.ipa` Sideloading*:
   - Use `Product → Archive` in Xcode (or build a `ReleaseForRunning` `.app` and zip `Payload/*.app` into an `.ipa`) to install with AltStore, SideStore, Sideloadly, or `xcrun devicectl device install app`. Keeping the same **Bundle Identifier** preserves all saves inside `Documents/`.

---

#### Step 4: Controls & Save Data

- **Refresh Rate**: ProMotion 120Hz is enabled by default on supported displays and can be toggled between **60 FPS / 120 FPS** in settings.
- **Offline MaLiang**: Draw gestures directly on-screen; CoreML + Vision runs locally on-device with no external server.
- **Saves**: Game progress (`playerData.json`, `poolEndless.json`, etc.) lives in the app container's `Documents/` folder with multi-profile isolation.

---

### ❓ Troubleshooting (FAQ)

<details>
<summary><b>1. MaLiang drawing recognition fails or CoreML weights are missing</b></summary>

Make sure Git LFS pulled the actual binary rather than a ~130-byte pointer file:
```bash
git lfs install && git lfs pull
ls -lh Assets/StreamingAssets/MaLiang/ViT_B32_Visual.mlmodelc/weights/weight.bin
```
Re-export from Unity once the file size reads ~168 MB.

</details>

<details>
<summary><b>2. Xcode fails with <code>User Script Sandboxing</code> errors</b></summary>

In Xcode Build Settings for `Unity-iPhone`, set **User Script Sandboxing** (`ENABLE_USER_SCRIPT_SANDBOXING`) to **`No`** (or pass `ENABLE_USER_SCRIPT_SANDBOXING=NO` on the `xcodebuild` command line).

</details>

<details>
<summary><b>3. Will my saves be lost when a free 7-day Apple ID provisioning profile expires?</b></summary>

**No.** Do **not** delete the app from your device—simply re-install over the existing app using the **same Apple ID and Bundle Identifier** via Xcode (`⌘R`) or AltStore/SideStore. All `Documents/` saves remain intact.

</details>

<details>
<summary><b>4. Why does Unity take several minutes the first time I open the project?</b></summary>

`Library/` is intentionally excluded by `.gitignore`. Unity only needs to re-import all ~82,300 files once on initial open; subsequent opens and incremental builds are fast.

</details>

<details>
<summary><b>5. How can I inspect changes from 4.1 to 4.2 or check out the 4.1 release?</b></summary>

Both `v4.1-ios` and `v4.2-ios` tags are preserved in this repository. Run `git diff v4.1-ios..v4.2-ios` to inspect the upgrade diff or `git checkout v4.1-ios` to access the 4.1 baseline. GitHub automatically redirects the legacy `PvZRH-4.1-iOS` URL here.

</details>

---

<div align="center">

### 📜 免责声明与致谢 · Disclaimer & Credits

本项目为《植物大战僵尸融合版》（**PvZ Fusion / LanPiaoPiao**）的**非商业粉丝向 iOS 平台学习研究移植工程**，原作版权及角色美术归原开发团队及 **PopCap Games / Electronic Arts** 所有。请勿用于任何商业用途或收费分发。

This repository is a **non-commercial fan porting & educational project** for *Plants vs. Zombies Fusion* (**LanPiaoPiao**). All original game IP and assets belong to their respective creators and **PopCap Games / Electronic Arts**. Not for commercial use or redistribution.

</div>
