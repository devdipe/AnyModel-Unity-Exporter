# AnyModel Unity Exporter v1.5.0

Initial public release of the Unity Editor exporter for **AnyModel** (`.mcavatar` / `.avanim`).

## Highlights

- `VRCPhysBone` & `VRCPhysBoneCollider` extraction including `integrationType`, `limitType` (`none`/`angle`/`hinge`/`polar`), per-segment curves, `limitRotation` orthonormal frames, `plane` colliders, `pbKey`, and **`insideBounds`**.
- `lilToon` / `Poiyomi` / `MToon` material parity including **`_OutlineWidthMask`**, **`_MainTexHSVG` + `_MainColorAdjustMask`**, Dissolve, premultiplied MatCap/Rim transparency flags, and hybrid custom GLSL export.
- `VRCPositionConstraint`, `VRCRotationConstraint`, `VRCParentConstraint`, `VRCAimConstraint`, inactive sources, external `(0,0,0)` `worldFixed` / `FreezeToWorld` anchors, and self-proximity contacts.
- Full FX/Action/Gesture animator & radial menu extraction with float tracks (`materialFloats`, `physicsFloats`, `constraintFloats`).

## Install

- **`.unitypackage` (recommended):** Import `AnyModel-Unity-Exporter-1.5.0.unitypackage` via **Assets → Import Package → Custom Package…** (or double-click it with Unity open).
- **`.zip`:** Extract `AnyModel-Unity-Exporter-1.5.0.zip` into your Unity project so scripts live under `Assets/AnyModelUnityExporter/Editor/`.

Then open **Tools → AnyModel → Avatar Exporter**.

Export your avatars into **`.minecraft/config/AnyModel/custom/`** (you can open it in-game via **C → Avatars → Open custom folder**, then click **Refresh** to select your avatar).
