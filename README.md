<div align="center">

<img src="Assets/AppIcon1024.png" width="128" height="128" alt="PvZ Fusion 4.2 iOS icon" />

# 🌻 Plants vs. Zombies Fusion 4.2 — English iOS / iPadOS Build
### 植物大战僵尸融合版 4.2 · iOS / iPadOS 英文版

<p>
  <img src="https://img.shields.io/badge/Unity-2022.3.62f1-000000?style=for-the-badge&logo=unity&logoColor=white" alt="Unity 2022.3.62f1" />
  <img src="https://img.shields.io/badge/Platform-iOS%20%2F%20iPadOS%2015.0%2B-007AFF?style=for-the-badge&logo=apple&logoColor=white" alt="iOS 15.0+" />
  <img src="https://img.shields.io/badge/Language-English-2E7D32?style=for-the-badge" alt="English" />
  <img src="https://img.shields.io/badge/Display-120Hz%20ProMotion-FF6F00?style=for-the-badge" alt="120Hz ProMotion" />
  <img src="https://img.shields.io/badge/Offline%20AI-CoreML%20ViT--B%2F32-8E24AA?style=for-the-badge" alt="CoreML ViT-B/32" />
</p>

<p>
  <a href="#credits"><b>❤️ Credits</b></a>
  &nbsp;·&nbsp;
  <a href="#get-the-ipa"><b>📦 Get the IPA</b></a>
  &nbsp;·&nbsp;
  <a href="#translation-status"><b>🌐 Translation status</b></a>
  &nbsp;·&nbsp;
  <a href="#build-it-yourself"><b>🛠️ Build it yourself</b></a>
  &nbsp;·&nbsp;
  <a href="#zh-cn"><b>🇨🇳 中文简介</b></a>
</p>

</div>

---

## What is this?

An **English-language** build of the native iOS / iPadOS port of **Plants vs. Zombies Fusion 4.2**.

It combines two community projects (full credits [below](#credits)):

- **The iOS port** by [Wuchangchangchang/PvZRH-4.2-iOS](https://github.com/Wuchangchangchang/PvZRH-4.2-iOS), which brings the full 4.2 game to iPhone and iPad.
- **The English translation** by [Teyliu/PVZF-Translation](https://github.com/Teyliu/PVZF-Translation/tree/4.2) (`4.2` branch), the community English translation of PvZ Fusion.

This repository adds a runtime layer that applies that translation inside the iOS build ([`Assets/Scripts/Localization`](Assets/Scripts/Localization)) and a GitHub Actions workflow that builds an unsigned `.ipa` in the cloud, so no Mac is needed.

---

### ✨ Features (from the base iOS port)

| Category | Details |
| :--- | :--- |
| **Complete 4.2 Content** | **784** Plants (`762` Almanac entries), **244** Zombies (including Stage Tour Car Boss & v4.2 bosses), **231+** Bullets, and **970+** active manifest Fusion Recipes (`1,079` directed fusion + `29` equipment recipes) with full PC 4.2 parity |
| **All Game Modes** | **Parallel Universe (`NewPVZ` / `level1.unity` 35 stages + custom combat/unlock tree/Almanac)**, **89** Adventure stages (Classic, NG+, Snow, Night Snow, Star, Skin, free stage select enabled), Travel / Odyssey / Purgatory / Cursed / Investment / Travel Rogue, Abyss, Classic Tower Defense (Evolution/Talent trees), **41** Survival stages, Endless, Gods Shooting & **Rogue Shooting Duo (`203`)**, **God Fruit Ninja (`202`)** & Fruit Ninja 1/2, **Walnut Tetris (`204`)**, AutoChess (20-round schedule), Small/Big/Hover/Zen Gardens, 92 I, Zombie stages, EVE (`NewEveData` / `recoverTimes`), Pure-Touch Rhythm + Chart Editor, Stargazing, DrawCards, Zombie Wars, I Am Zomboss, Vector War, Zuma, 2048, Bejeweled, Jigsaw, ScratchOff, Minesweeper, Billiards/Pinball, and Chess |
| **iOS Performance & Graphics** | Native **Metal** shader compatibility, **120Hz ProMotion** support (toggleable 60 / 120 FPS in-game), and iPadOS `UIScene` full-screen lifecycle bridge |
| **Offline MaLiang AI** | On-device **CoreML (`ViT_B32_Visual.mlmodelc`) + Vision** recognition pipeline — draw to summon plants completely offline with zero PC backend required |
| **Touch & UX Enhancements** | Full touch gesture support, mid-level Save in pause menu, full-body Zombie Almanac portraits, double-selection (`2×` sun cost) plant cards, and isolated multi-profile saves |

---

<a id="translation-status"></a>

## 🌐 Translation status

| Area | Status |
| :--- | :--- |
| **Main menu** | ✅ English: signs, buttons, Odyssey key, Fusion Showcase, Recommended Levels, Parallel Worlds portal |
| **Almanac** | ✅ 742 / 762 plants and 239 / 243 zombies. The newest 4.2 additions are still Chinese |
| **In-level banners** | ✅ Ready / Set / Plant, Huge Wave, Final Wave, flag meter |
| **Classic modes and tips** | ✅ Mostly English (Adventure, I, Zombie tips, custom levels, Abyss buffs) |
| **Newer 4.1 / 4.2 modes** | ⚠️ Partial. Roguelike Adventure, mini-games, Big Garden, new 4.2 plants and the Parallel Worlds mode still show a lot of Chinese |

Translations are loaded at runtime from [`Assets/StreamingAssets/Localization/English`](Assets/StreamingAssets/Localization/English). To improve coverage, add entries to `Strings/translation_strings.json` (exact matches) or `Strings/translation_regexs.json` (patterns), or drop an English PNG with the same file name as the original texture into `Textures/`.

---

<a id="get-the-ipa"></a>

## 📦 Get the IPA (GitHub Actions)

The [`Build PvZ Fusion 4.2 EN (iOS .ipa)`](.github/workflows/build-ios-ipa.yml) workflow exports the Xcode project with Unity on Linux, then compiles it on a macOS runner.

1. Fork this repository and add these repository secrets: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`.
2. Open **Actions → Build PvZ Fusion 4.2 EN (iOS .ipa) → Run workflow**. You can optionally set your own bundle identifier.
3. When the run finishes (about 45 minutes), download the **`PvZ-Fusion-4.2-EN-unsigned-ipa`** artifact. It is kept for 14 days.
4. The IPA is **unsigned**. Sideload it with AltStore, SideStore, Sideloadly or a similar tool, which signs it with your Apple ID.

> [!TIP]
> Reinstall with the same bundle identifier to keep your saves when a free 7-day signature expires.

---

<a id="build-it-yourself"></a>

## 🛠️ Build it yourself (macOS + Xcode)

### 📋 Prerequisites

| Requirement | Version / Specification | Notes |
| :--- | :--- | :--- |
| **macOS** | macOS 13+ (Apple Silicon recommended) | Required to export and compile Xcode iOS builds |
| **Xcode** | Xcode 15.0+ / 16.x | Launch at least once to finish iOS SDK component installation |
| **Unity** | **`2022.3.62f1`** | Must include the **iOS Build Support** module |
| **Git & Git LFS** | Git 2.30+ & **Git LFS** | Required to fetch the 167.6 MB CoreML `weight.bin` file |
| **Apple ID** | Free personal Apple ID or Paid Developer Account | Free accounts work via Xcode/AltStore (7-day re-sign); paid accounts last 1 year |
| **Target Device** | iPhone / iPad (**iOS / iPadOS 15.0+**, `arm64`) | USB cable + **Developer Mode** enabled on device |

#### Step 1: Install Git LFS & Clone the Repository

> [!IMPORTANT]
> This repo tracks the 167.6 MB CoreML weights (`Assets/StreamingAssets/MaLiang/ViT_B32_Visual.mlmodelc/weights/weight.bin`) with **Git LFS**. Run `git lfs install` before cloning.

```bash
brew install git-lfs
git lfs install
git clone https://github.com/ArmanNAA/pvzfusionipa.git
cd pvzfusionipa

# Should show ~168M. If it shows ~130 bytes, run: git lfs pull
ls -lh Assets/StreamingAssets/MaLiang/ViT_B32_Visual.mlmodelc/weights/weight.bin
```

#### Step 2: Configure Signing Identifiers & Export the Xcode Project

Personal identifiers have been sanitized to generic placeholders (`com.example.pvzrh` and `YOUR_APPLE_TEAM_ID`). Choose **Option A (GUI)** or **Option B (CLI)**:

##### Option A: Unity Editor GUI (Recommended for Beginners)

1. Open **Unity Hub** → **Add → Add project from disk**, select the `pvzfusionipa` folder, and open it with **`Unity 2022.3.62f1`**.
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
<summary><b>5. Some text is still in Chinese</b></summary>

See [Translation status](#translation-status). The translation pack covers most classic content, but many of the newest 4.1 / 4.2 modes aren't translated yet. Contributions to the JSON tables are welcome.

</details>

---

<a id="credits"></a>

## ❤️ Credits

This project would not exist without the following people and projects.

### Base iOS Unity port
**[Wuchangchangchang/PvZRH-4.2-iOS](https://github.com/Wuchangchangchang/PvZRH-4.2-iOS)** is the native Unity `2022.3.62f1` iOS / iPadOS port of PvZ Fusion 4.2. All of the game logic, iOS touch and rendering adaptations, 120 Hz ProMotion support, the offline CoreML MaLiang pipeline and the Xcode export tooling come from this project.

### English translation assets
**[Teyliu/PVZF-Translation](https://github.com/Teyliu/PVZF-Translation/tree/4.2)** (`4.2` branch) provides the community English almanac JSONs, UI string and regex tables, translated textures, and `English.ttf`. See that repository for its full list of translators, texture artists and contributors.

### Original game
**Plants vs. Zombies Fusion (植物大战僵尸融合版)** by **蓝飘飘fly (LanPiaoPiaoFly)**: programming, direction and animation. Art and visual direction by **机鱼吐司 (Gfishtus)**, with video editing by 梦珞, animation help by 射命丸文 and art help by 蓝蝶. The game is free; please support the original creators.

### Plants vs. Zombies
*Plants vs. Zombies* and all related characters and assets are the property of **PopCap Games / Electronic Arts**.

### This repository
English runtime localization layer, sprite-swap fixes, the "Parallel Worlds" portal texture, and the cloud IPA build workflow.

---

<a id="zh-cn"></a>

## 🇨🇳 中文简介

本仓库是《植物大战僵尸融合版》4.2 iOS / iPadOS 移植版的**英文版本**：

- iOS 移植基于 [Wuchangchangchang/PvZRH-4.2-iOS](https://github.com/Wuchangchangchang/PvZRH-4.2-iOS)（完整中文文档、安装教程请参阅原仓库）。
- 英文翻译资源来自 [Teyliu/PVZF-Translation](https://github.com/Teyliu/PVZF-Translation/tree/4.2)（`4.2` 分支）。
- 原作：蓝飘飘fly（程序 / 策划 / 动画）、机鱼吐司（美术）。

---

<div align="center">

### 📜 Disclaimer · 免责声明

This is a **non-commercial fan project**. All original game IP and assets belong to their respective creators and **PopCap Games / Electronic Arts**. Not for commercial use or paid distribution.

本项目为**非商业粉丝向**移植工程，原作版权归原开发团队及 **PopCap Games / Electronic Arts** 所有，请勿用于任何商业用途或收费分发。

</div>
