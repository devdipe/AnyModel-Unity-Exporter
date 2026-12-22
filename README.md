# AnyModel Unity Exporter

Unity Editor exporter for converting VRChat / Humanoid avatars into `.mcavatar` packages (with `.avanim` actions, `animator.avcontroller`, `wheel_layout.json`, and shaders) for the **AnyModel** Minecraft mod.

Companion Blender add-on: [devdipe/AnyModel-Blender-Addon](https://github.com/devdipe/AnyModel-Blender-Addon)

## Features (v1.5.0)

- **Rig & Morphs**: Humanoid rig export (`NZM4`), SkinnedMeshRenderer grouping, `AMOR1` BlendShapes, eye look limits, eyelid blink, and viseme bindings.
- **VRChat PhysBones & Colliders**: Calibrated 60 Hz VRChat PhysBone parameters (`integrationType`, `limitType` none/angle/hinge/polar, per-segment curves, orthonormal `limitRotation` frames, `pbKey`), sphere/capsule/`plane` colliders, and **`insideBounds`** enclosure collider support.
- **Constraints & Contacts**: `VRCPositionConstraint`, `VRCRotationConstraint`, `VRCParentConstraint`, `VRCAimConstraint` (including `active: false` / `weight: 0` sources and external `(0,0,0)` `worldFixed` / `FreezeToWorld` anchors), plus self-proximity `VRCContactSender` / `VRCContactReceiver`.
- **Shaders & Materials**: `lilToon`, `Poiyomi`, and `MToon` extraction with 2-step toon shadows, MatCap 1st/2nd, Rim/RimShade, Backlight, Reflection/Specular/Aniso, Dissolve, **`_MainTexHSVG` + `_MainColorAdjustMask`**, **`_OutlineWidthMask`**, premultiplied transparency flags, and hybrid custom GLSL shader export.
- **Animator & Menus**: VRChat FX/Action/Gesture controllers, radial expression menus, `materialFloats` / `physicsFloats` / `constraintFloats` tracks, and optional NDMF / VRCFury preprocessing.

## Install in Unity

- **Option 1 (`.unitypackage` — recommended):** Download `AnyModel-Unity-Exporter-1.5.0.unitypackage` from [GitHub Releases](https://github.com/devdipe/AnyModel-Unity-Exporter/releases/latest) and double-click it (or in Unity: **Assets → Import Package → Custom Package…**).
- **Option 2 (`.zip`):** Download `AnyModel-Unity-Exporter-1.5.0.zip` from [GitHub Releases](https://github.com/devdipe/AnyModel-Unity-Exporter/releases/latest) and extract it into your Unity project so scripts live under `Assets/AnyModelUnityExporter/Editor/` (tested on Unity **2022.3.22f1**).

Wait for Unity to compile, then open **Tools → AnyModel → Avatar Exporter**.

## Where to Export Avatars

Export your avatars (`.mcavatar` package / folder) directly into your Minecraft instance's **`config/AnyModel/custom/`** folder:

```text
.minecraft/config/AnyModel/custom/
```

Tip: You can also open that folder directly from inside Minecraft via **C → Avatars → Open custom folder**. After exporting or copying the avatar there, click **Refresh** and select it!

## Contents

- `Assets/AnyModelUnityExporter/Editor/` — pure C# Unity Editor scripts (no VRChat/Unity SDK binaries bundled).
  - `AnyModelExporterWindow.cs`
  - `AnyModelExporterCore.cs`
  - `AnyModelVrcExtractor.cs`
  - `AnyModelMaterialExtractor.cs`
  - `AnyModelAnimatorExtractor.cs`
  - `AnyModelConstraints.cs`
  - `AnyModelCustomShaderExporter.cs`
  - `AnyModelBatchAudit.cs`

## Not included

No Unity SDKs, VRChat SDK packages, shader packs, user avatars, `.blend`/`.prefab`/`.mcavatar` files, or Minecraft `.jar` files are included. The Minecraft mod JAR is distributed separately on CurseForge.
