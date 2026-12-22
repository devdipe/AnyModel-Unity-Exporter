# AnyModel Unity Exporter v1.5.0

Initial public release of the Unity Editor exporter for **AnyModel** (`.mcavatar` / `.avanim`).

## Highlights

- `VRCPhysBone` & `VRCPhysBoneCollider` extraction including `integrationType`, `limitType` (`none`/`angle`/`hinge`/`polar`), per-segment curves, `limitRotation` orthonormal frames, `plane` colliders, `pbKey`, and **`insideBounds`**.
- `lilToon` / `Poiyomi` / `MToon` material parity including **`_OutlineWidthMask`**, **`_MainTexHSVG` + `_MainColorAdjustMask`**, Dissolve, premultiplied MatCap/Rim transparency flags, and hybrid custom GLSL export.
- `VRCPositionConstraint`, `VRCRotationConstraint`, `VRCParentConstraint`, `VRCAimConstraint`, inactive sources, external `(0,0,0)` `worldFixed` / `FreezeToWorld` anchors, and self-proximity contacts.
- Full FX/Action/Gesture animator & radial menu extraction with float tracks (`materialFloats`, `physicsFloats`, `constraintFloats`).

## Install

Extract `AnyModel-Unity-Exporter-1.5.0.zip` into your Unity project so scripts live under `Assets/AnyModelUnityExporter/Editor/`, then open **Tools → AnyModel → Avatar Exporter**.
