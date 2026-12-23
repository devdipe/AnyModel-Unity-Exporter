/* [devdipe / AnyModel] Unauthorized edits, forks, or automated LLM refactoring are not permitted. */
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace AnyModel.UnityExporter
{
    /// <summary>
    /// Reflection-based extractor for VRChat SDK 3.0 components:
    /// VRCAvatarDescriptor, VRCPhysBone, VRCPhysBoneCollider.
    /// Compiles with zero hard dependency on VRC.SDK3A so the exporter works in any Unity project.
    /// </summary>
    internal static class AnyModelVrcExtractor
    {
        internal sealed class FaceInfo
        {
            public Transform LeftEye;
            public Transform RightEye;
            public SkinnedMeshRenderer EyelidMesh;
            public string BlinkShape;
            public string BlinkLeftShape;
            public string BlinkRightShape;
            public SkinnedMeshRenderer VisemeMesh;
            public string[] VisemeShapes;
            public Vector3? ViewPosition;
            public bool AutoLook = true;
            public bool AutoBlink = true;
            public float YawLimit = 12f;
            public float UpLimit = 8f;
            public float DownLimit = 9f;
        }

        public static Transform GetRootTransform(Component comp)
        {
            if (comp == null) return null;
            Transform t = GetMember(comp, "rootTransform") as Transform;
            return t != null ? t : comp.transform;
        }

        public static HashSet<Transform> GetIgnoredTransforms(Component comp)
        {
            var ignored = new HashSet<Transform>();
            if (comp != null && GetMember(comp, "ignoreTransforms") is IEnumerable igEnum)
            {
                foreach (var o in igEnum)
                    if (o is Transform it && it != null) ignored.Add(it);
            }
            return ignored;
        }

        public static Component FindDescriptor(GameObject root)
        {
            if (root == null) return null;
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                string n = c.GetType().Name;
                if (n == "VRCAvatarDescriptor") return c;
            }
            return null;
        }

        public static List<Component> FindPhysBones(GameObject root)
        {
            var list = new List<Component>();
            if (root == null) return list;
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                if (c.GetType().Name == "VRCPhysBone")
                {
                    if (c is Behaviour b && !b.enabled) continue;
                    list.Add(c);
                }
            }
            return list;
        }

        public static List<Component> FindContacts(GameObject root)
        {
            var list = new List<Component>();
            if (root == null) return list;
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                string n = c.GetType().Name;
                if (n == "VRCContactSender" || n == "VRCContactReceiver")
                {
                    if (c is Behaviour b && !b.enabled) continue;
                    list.Add(c);
                }
            }
            return list;
        }

        public static string BuildContactsJson(
            GameObject root,
            Dictionary<Transform, string> boneNames,
            Dictionary<Transform, Matrix4x4> boneGlobalMats,
            Func<Vector3, Vector3> worldPointToEngine,
            Func<Vector3, Vector3> worldDirToEngine,
            float unitScale)
        {
            var comps = FindContacts(root);
            if (comps.Count == 0) return null;
            var senders = new List<string>();
            var receivers = new List<string>();
            foreach (var c in comps)
            {
                string typeName = c.GetType().Name;
                bool isReceiver = typeName == "VRCContactReceiver";
                if (isReceiver)
                {
                    if (!GetBoolMember(c, "allowSelf", true)) continue;
                    string param = GetMember(c, "parameter") as string;
                    if (string.IsNullOrWhiteSpace(param)) continue;
                }
                Transform t = GetMember(c, "rootTransform") as Transform;
                if (t == null) t = c.transform;
                Transform boneT = FindNearestExportedBoneTransform(t, boneNames);
                if (boneT == null || !boneNames.TryGetValue(boneT, out string boneName)) continue;

                string shapeName = (GetMember(c, "shapeType")?.ToString() ?? "Sphere").ToLowerInvariant();
                string shape = (shapeName == "capsule" || shapeName == "1") ? "capsule" : "sphere";
                float radius = GetFloatMember(c, "radius", 0.05f);
                float height = GetFloatMember(c, "height", 0f);
                Vector3 pos = GetVector3Member(c, "position", Vector3.zero);
                Quaternion rot = GetQuaternionMember(c, "rotation", Quaternion.identity);
                float lossy = (Mathf.Abs(t.lossyScale.x) + Mathf.Abs(t.lossyScale.y) + Mathf.Abs(t.lossyScale.z)) / 3f;
                if (lossy < 1e-5f) lossy = 1f;
                float rCm = Mathf.Clamp(radius * lossy * unitScale, 0.25f, 200f);
                Vector3 worldCenter = t.TransformPoint(pos);
                Matrix4x4 invBone = boneGlobalMats[boneT].inverse;
                Vector3 halfAxis = shape == "capsule" && height > radius * 2f
                    ? (t.rotation * rot * Vector3.up) * ((height * 0.5f - radius) * lossy)
                    : Vector3.zero;
                Vector3 offA = invBone.MultiplyPoint3x4(worldPointToEngine(worldCenter - halfAxis));
                Vector3 offB = invBone.MultiplyPoint3x4(worldPointToEngine(worldCenter + halfAxis));

                var tagsJson = new List<string>();
                if (GetMember(c, "collisionTags") is IEnumerable tagEnum)
                {
                    foreach (var tg in tagEnum)
                        if (tg != null && !string.IsNullOrEmpty(tg.ToString()))
                            tagsJson.Add(ExtractedMaterial.JsonStr(tg.ToString()));
                }
                if (tagsJson.Count == 0) continue;

                if (!isReceiver)
                {
                    if (senders.Count >= 256) continue;
                    senders.Add("{\"bone\":" + ExtractedMaterial.JsonStr(boneName) +
                        ",\"shape\":" + ExtractedMaterial.JsonStr(shape) +
                        ",\"offset\":" + Vec3Json(offA) +
                        ",\"tail\":" + Vec3Json(offB) +
                        ",\"radius\":" + Fmt(rCm) +
                        ",\"tags\":[" + string.Join(",", tagsJson) + "]}");
                }
                else
                {
                    if (receivers.Count >= 256) continue;
                    string param = GetMember(c, "parameter") as string;
                    string rTypeRaw = (GetMember(c, "receiverType")?.ToString() ?? "Constant").ToLowerInvariant();
                    string rType = rTypeRaw.Contains("prox") || rTypeRaw == "2" ? "proximity"
                                 : rTypeRaw.Contains("enter") || rTypeRaw == "1" ? "onenter" : "constant";
                    float minVel = Mathf.Max(0f, GetFloatMember(c, "minVelocity", 0f));
                    receivers.Add("{\"bone\":" + ExtractedMaterial.JsonStr(boneName) +
                        ",\"shape\":" + ExtractedMaterial.JsonStr(shape) +
                        ",\"offset\":" + Vec3Json(offA) +
                        ",\"tail\":" + Vec3Json(offB) +
                        ",\"radius\":" + Fmt(rCm) +
                        ",\"tags\":[" + string.Join(",", tagsJson) + "]" +
                        ",\"parameter\":" + ExtractedMaterial.JsonStr(param) +
                        ",\"receiverType\":" + ExtractedMaterial.JsonStr(rType) +
                        ",\"minVelocity\":" + Fmt(minVel) + "}");
                }
            }
            if (senders.Count == 0 || receivers.Count == 0) return null;
            return "{\"senders\":[" + string.Join(",", senders) + "],\"receivers\":[" + string.Join(",", receivers) + "]}";
        }

        public static List<Component> FindPhysBoneColliders(GameObject root)
        {
            var list = new List<Component>();
            if (root == null) return list;
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                if (c.GetType().Name == "VRCPhysBoneCollider")
                {
                    if (c is Behaviour b && !b.enabled) continue;
                    list.Add(c);
                }
            }
            return list;
        }

        public static FaceInfo ExtractFaceInfo(GameObject root, Animator animator)
        {
            var info = new FaceInfo();
            if (animator != null && animator.isHuman)
            {
                info.LeftEye = animator.GetBoneTransform(HumanBodyBones.LeftEye);
                info.RightEye = animator.GetBoneTransform(HumanBodyBones.RightEye);
            }

            Component desc = FindDescriptor(root);
            if (desc != null)
            {
                object vp = GetMember(desc, "ViewPosition");
                if (vp is Vector3 v3) info.ViewPosition = v3;

                // Eye Look Settings
                bool eyeLookEnabled = GetBoolMember(desc, "enableEyeLook", true);
                info.AutoLook = eyeLookEnabled;
                object eyeSettings = GetMember(desc, "customEyeLookSettings");
                if (eyeSettings != null)
                {
                    var le = GetMember(eyeSettings, "leftEye") as Transform;
                    var re = GetMember(eyeSettings, "rightEye") as Transform;
                    if (le != null) info.LeftEye = le;
                    if (re != null) info.RightEye = re;

                    string eyelidType = (GetMember(eyeSettings, "eyelidType")?.ToString() ?? "Blendshapes").ToLowerInvariant();
                    if (eyelidType == "blendshapes" || eyelidType == "2")
                    {
                        var eyelidSmr = GetMember(eyeSettings, "eyelidsSkinnedMesh") as SkinnedMeshRenderer;
                        var eyelidIndices = GetMember(eyeSettings, "eyelidsBlendshapes") as int[];
                        if (eyelidSmr != null && eyelidSmr.sharedMesh != null && eyelidIndices != null && eyelidIndices.Length > 0)
                        {
                            info.EyelidMesh = eyelidSmr;
                            int idx = eyelidIndices[0];
                            if (idx >= 0 && idx < eyelidSmr.sharedMesh.blendShapeCount)
                                info.BlinkShape = eyelidSmr.sharedMesh.GetBlendShapeName(idx);
                        }
                    }

                    // Extract real eye rotation limits from VRCAvatarDescriptor (axis-independent Quaternion.Angle from straight pose)
                    float upDeg = ExtractEyeRotationAngle(eyeSettings, "eyesLookingUp");
                    float downDeg = ExtractEyeRotationAngle(eyeSettings, "eyesLookingDown");
                    float leftDeg = ExtractEyeRotationAngle(eyeSettings, "eyesLookingLeft");
                    float rightDeg = ExtractEyeRotationAngle(eyeSettings, "eyesLookingRight");
                    float yawDeg = Mathf.Max(leftDeg, rightDeg);
                    if (yawDeg > 0.5f) info.YawLimit = Mathf.Clamp(yawDeg, 1f, 45f);
                    if (upDeg > 0.5f) info.UpLimit = Mathf.Clamp(upDeg, 1f, 35f);
                    if (downDeg > 0.5f) info.DownLimit = Mathf.Clamp(downDeg, 1f, 35f);
                }
                info.AutoBlink = eyeLookEnabled && (!string.IsNullOrEmpty(info.BlinkShape)
                    || !string.IsNullOrEmpty(info.BlinkLeftShape)
                    || !string.IsNullOrEmpty(info.BlinkRightShape));

                // LipSync Visemes
                var vSmr = GetMember(desc, "VisemeSkinnedMesh") as SkinnedMeshRenderer;
                var vNames = GetMember(desc, "VisemeBlendShapes") as string[];
                if (vSmr != null && vNames != null && vNames.Length > 0)
                {
                    info.VisemeMesh = vSmr;
                    info.VisemeShapes = vNames;
                }
            }

            return info;
        }

// © 2026 devdipe — AnyModel. Viewing and official use only; no AI/LLM modifications without permission.
        public static string BuildPhysicsJson(
            GameObject root,
            Dictionary<Transform, string> boneNames,
            Dictionary<Transform, Matrix4x4> boneGlobalMats,
            HashSet<string> humanoidBoneNames,
            Func<Vector3, Vector3> worldPointToEngine,
            float unitScale)
        {
            return BuildPhysicsJson(root, boneNames, boneGlobalMats, humanoidBoneNames, worldPointToEngine, null, unitScale);
        }

        public static string BuildPhysicsJson(
            GameObject root,
            Dictionary<Transform, string> boneNames,
            Dictionary<Transform, Matrix4x4> boneGlobalMats,
            HashSet<string> humanoidBoneNames,
            Func<Vector3, Vector3> worldPointToEngine,
            Func<Vector3, Vector3> worldDirToEngine,
            float unitScale)
        {
            Func<Vector3, Vector3> dirConvert = worldDirToEngine ?? (d => (worldPointToEngine(d) - worldPointToEngine(Vector3.zero)).normalized);
            var colliders = FindPhysBoneColliders(root);
            var colliderIndexMap = new Dictionary<Component, int>();
            var colliderJsonList = new List<string>();

            foreach (var col in colliders)
            {
                if (colliderJsonList.Count >= 512)
                {
                    Debug.LogWarning("[AnyModel] Avatar exceeds 512 PhysBone colliders; skipping extra colliders.");
                    break;
                }
                Transform t = GetMember(col, "rootTransform") as Transform;
                if (t == null) t = col.transform;
                Transform boneT = FindNearestExportedBoneTransform(t, boneNames);
                if (boneT == null || !boneNames.TryGetValue(boneT, out string boneName)) continue;

                string shapeName = (GetMember(col, "shapeType")?.ToString() ?? "Sphere").ToLowerInvariant();
                bool isPlane = shapeName == "plane" || shapeName == "2";
                string shape = isPlane ? "plane" : ((shapeName == "capsule" || shapeName == "1") ? "capsule" : "sphere");

                float radius = GetFloatMember(col, "radius", 0.05f);
                float height = GetFloatMember(col, "height", 0f);
                bool insideBounds = GetBoolMember(col, "insideBounds", false);
                Vector3 pos = GetVector3Member(col, "position", Vector3.zero);
                Quaternion rot = GetQuaternionMember(col, "rotation", Quaternion.identity);

                float lossy = (Mathf.Abs(t.lossyScale.x) + Mathf.Abs(t.lossyScale.y) + Mathf.Abs(t.lossyScale.z)) / 3f;
                float rCm = isPlane ? 0f : Mathf.Clamp(radius * lossy * unitScale, 0.25f, 60f);

                Vector3 worldCenter = t.TransformPoint(pos);
                Matrix4x4 invBone = boneGlobalMats[boneT].inverse;
                int myIdx = colliderJsonList.Count;
                string cName = $"{boneName}_{myIdx}";
                colliderIndexMap[col] = myIdx;
                if (isPlane)
                {
                    Vector3 worldNormal = (t.rotation * rot * Vector3.up).normalized;
                    Vector3 offP = invBone.MultiplyPoint3x4(worldPointToEngine(worldCenter));
                    Vector3 normEng = dirConvert(worldNormal);
                    Vector3 normLocal = invBone.MultiplyVector(normEng);
                    if (normLocal.sqrMagnitude < 1e-8f) normLocal = Vector3.up;
                    else normLocal.Normalize();
                    colliderJsonList.Add(
                        "{" +
                        "\"name\":" + ExtractedMaterial.JsonStr(cName) +
                        ",\"bone\":" + ExtractedMaterial.JsonStr(boneName) +
                        ",\"shape\":\"plane\"" +
                        ",\"offset\":" + Vec3Json(offP) +
                        ",\"tail\":" + Vec3Json(normLocal) +
                        ",\"normal\":" + Vec3Json(normLocal) +
                        ",\"radius\":0" +
                        "}");
                }
                else
                {
                    Vector3 halfAxis = shape == "capsule" && height > radius * 2f
                        ? (t.rotation * rot * Vector3.up) * ((height * 0.5f - radius) * lossy)
                        : Vector3.zero;
                    Vector3 offA = invBone.MultiplyPoint3x4(worldPointToEngine(worldCenter - halfAxis));
                    Vector3 offB = invBone.MultiplyPoint3x4(worldPointToEngine(worldCenter + halfAxis));
                    colliderJsonList.Add(
                        "{" +
                        "\"name\":" + ExtractedMaterial.JsonStr(cName) +
                        ",\"bone\":" + ExtractedMaterial.JsonStr(boneName) +
                        ",\"shape\":" + ExtractedMaterial.JsonStr(shape) +
                        ",\"offset\":" + Vec3Json(offA) +
                        ",\"tail\":" + Vec3Json(offB) +
                        ",\"radius\":" + Fmt(rCm) +
                        (insideBounds ? ",\"insideBounds\":true" : "") +
                        "}");
                }
            }

            var physBones = FindPhysBones(root);
            var chainJsonList = new List<string>();
            var usedBones = new HashSet<Transform>();
            int totalSegments = 0;
            int chainIdx = 0;

            foreach (var pb in physBones)
            {
                if (chainJsonList.Count >= 512 || totalSegments >= 2048)
                {
                    Debug.LogWarning("[AnyModel] Avatar exceeds 512 physics chains or 2048 segments; skipping extra PhysBones.");
                    break;
                }
                Transform rootT = GetRootTransform(pb);
                var ignored = GetIgnoredTransforms(pb);

                float rootLossy = (Mathf.Abs(rootT.lossyScale.x) + Mathf.Abs(rootT.lossyScale.y) + Mathf.Abs(rootT.lossyScale.z)) / 3f;
                if (rootLossy < 1e-5f) rootLossy = 1f;

                string intStr = (GetMember(pb, "integrationType")?.ToString() ?? "Advanced").ToLowerInvariant();
                bool isSimplified = intStr == "simplified" || intStr == "0";
                string integrationName = isSimplified ? "simplified" : "advanced";

                string mcStr = (GetMember(pb, "multiChildType")?.ToString() ?? "Ignore").ToLowerInvariant();
                bool avgChildren = mcStr == "average" || mcStr == "2";

                float basePull = GetFloatMember(pb, "pull", 0.2f);
                float baseSpring = GetFloatMember(pb, "spring", 0.2f);
                float baseStiff = isSimplified ? 0f : GetFloatMember(pb, "stiffness", 0.2f);
                float baseGrav = GetFloatMember(pb, "gravity", 0f);
                float baseFalloff = GetFloatMember(pb, "gravityFalloff", 0f);
                float baseImm = GetFloatMember(pb, "immobile", 0f);
                float baseRadius = GetFloatMember(pb, "radius", 0.02f);

                float pull = Mathf.Clamp01(basePull * SampleCurveMean(pb, "pullCurve"));
                float spring = Mathf.Clamp01(baseSpring * SampleCurveMean(pb, "springCurve"));
                float stiffness = isSimplified ? 0f : Mathf.Clamp01(baseStiff * SampleCurveMean(pb, "stiffnessCurve"));
                float gravity = Mathf.Clamp(baseGrav * SampleCurveMean(pb, "gravityCurve"), -1f, 1f);
                float gravityFalloff = Mathf.Clamp01(baseFalloff * SampleCurveMean(pb, "gravityFalloffCurve"));
                float immobile = Mathf.Clamp01(baseImm * SampleCurveMean(pb, "immobileCurve"));
                float radius = Mathf.Clamp(baseRadius * SampleCurveMean(pb, "radiusCurve") * rootLossy * unitScale, 0.2f, 20f);

                string limitRaw = (GetMember(pb, "limitType")?.ToString() ?? "Angle").ToLowerInvariant();
                string limitName = (limitRaw == "none" || limitRaw == "0") ? "none"
                    : (limitRaw == "hinge" || limitRaw == "2") ? "hinge"
                    : (limitRaw == "polar" || limitRaw == "3") ? "polar" : "angle";
                float baseMaxX = GetFloatMember(pb, "maxAngleX", 45f);
                float baseMaxZ = GetFloatMember(pb, "maxAngleZ", limitName == "angle" ? baseMaxX : 0f);
                Vector3 baseLimRot = GetVector3Member(pb, "limitRotation", Vector3.zero);
                float maxAngleXMean = limitName == "none" ? 160f : Mathf.Clamp(baseMaxX * SampleCurveMean(pb, "maxAngleXCurve"), 0.5f, 160f);
                float maxAngleZMean = limitName == "none" ? 160f : (limitName == "polar" ? Mathf.Clamp(baseMaxZ * SampleCurveMean(pb, "maxAngleZCurve"), 0.5f, 160f) : (limitName == "angle" ? maxAngleXMean : 0f));
                float maxAngle = limitName == "none" ? 160f : Mathf.Clamp(Mathf.Max(maxAngleXMean, maxAngleZMean), 2f, 160f);
                Vector3 endpointPos = GetVector3Member(pb, "endpointPosition", Vector3.zero);

                var colRefs = new List<int>();
                var colSeen = new HashSet<int>();
                if (GetMember(pb, "colliders") is IEnumerable colEnum)
                {
                    foreach (var o in colEnum)
                        if (o is Component cc && colliderIndexMap.TryGetValue(cc, out int cIdx) && colSeen.Add(cIdx))
                            colRefs.Add(cIdx);
                }

                var leafChains = new List<List<Transform>>();
                CollectChains(rootT, ignored, boneNames, new List<Transform>(), leafChains);

                foreach (var chain in leafChains)
                {
                    if (chainJsonList.Count >= 512 || totalSegments >= 2048)
                {
                    Debug.LogWarning("[AnyModel] Avatar exceeds 512 physics chains or 2048 segments; skipping extra PhysBones.");
                    break;
                }
                    if (chain.Count == 0) continue;
                    var boneEntries = new List<string>();
                    for (int i = 0; i < chain.Count; i++)
                    {
                        Transform b = chain[i];
                        if (!boneNames.TryGetValue(b, out string bName)) continue;
                        if (humanoidBoneNames.Contains(bName) || HasHumanoidDescendant(b, boneNames, humanoidBoneNames)) continue;
                        if (!usedBones.Add(b)) continue;

                        Vector3 tipWorld;
                        if (i + 1 < chain.Count)
                        {
                            tipWorld = chain[i + 1].position;
                        }
                        else if (endpointPos.sqrMagnitude > 1e-6f)
                        {
                            tipWorld = b.TransformPoint(endpointPos);
                        }
                        else if (avgChildren && b.childCount > 1)
                        {
                            Vector3 sum = Vector3.zero;
                            int cnt = 0;
                            for (int ci = 0; ci < b.childCount; ci++)
                            {
                                var ch = b.GetChild(ci);
                                if (!ignored.Contains(ch) && (ch.position - b.position).sqrMagnitude > 1e-6f)
                                {
                                    sum += ch.position;
                                    cnt++;
                                }
                            }
                            tipWorld = cnt > 0 ? (sum / cnt) : b.GetChild(0).position;
                        }
                        else if (b.childCount > 0 && (b.GetChild(0).position - b.position).sqrMagnitude > 1e-6f)
                        {
                            // Use real authored end-bone transform when present (e.g., unskinned _end tip)
                            tipWorld = b.GetChild(0).position;
                        }
                        else
                        {
                            // VRChat does not simulate terminal leaf bones with no child transform and zero endpointPosition.
                            continue;
                        }

                        Matrix4x4 invBone = boneGlobalMats[b].inverse;
                        Vector3 tipLocalCm = invBone.MultiplyPoint3x4(worldPointToEngine(tipWorld));
                        if (tipLocalCm.sqrMagnitude < 0.01f) tipLocalCm = new Vector3(0f, -5f, 0f);
                        float tNorm = chain.Count > 1 ? (float)i / (chain.Count - 1) : 1f;

                        // Sample every VRChat curve at this exact bone's normalized chain position!
                        float bPull = Mathf.Clamp01(basePull * SampleCurveAt(pb, "pullCurve", tNorm));
                        float bSpring = Mathf.Clamp01(baseSpring * SampleCurveAt(pb, "springCurve", tNorm));
                        float bStiff = isSimplified ? 0f : Mathf.Clamp01(baseStiff * SampleCurveAt(pb, "stiffnessCurve", tNorm));
                        float bGrav = Mathf.Clamp(baseGrav * SampleCurveAt(pb, "gravityCurve", tNorm), -1f, 1f);
                        float bFalloff = Mathf.Clamp01(baseFalloff * SampleCurveAt(pb, "gravityFalloffCurve", tNorm));
                        float bImm = Mathf.Clamp01(baseImm * SampleCurveAt(pb, "immobileCurve", tNorm));
                        float bRad = Mathf.Clamp(baseRadius * SampleCurveAt(pb, "radiusCurve", tNorm) * rootLossy * unitScale, 0.2f, 20f);
                        float bMaxX = limitName == "none" ? 160f : Mathf.Clamp(baseMaxX * SampleCurveAt(pb, "maxAngleXCurve", tNorm), 0.5f, 160f);
                        float bMaxZ = limitName == "none" ? 160f : (limitName == "polar" ? Mathf.Clamp(baseMaxZ * SampleCurveAt(pb, "maxAngleZCurve", tNorm), 0.5f, 160f) : (limitName == "angle" ? bMaxX : 0f));

                        Vector3 limEuler = new Vector3(
                            baseLimRot.x * SampleCurveAt(pb, "limitRotationXCurve", tNorm),
                            baseLimRot.y * SampleCurveAt(pb, "limitRotationYCurve", tNorm),
                            baseLimRot.z * SampleCurveAt(pb, "limitRotationZCurve", tNorm));
                        Vector3 restWorldDir = (tipWorld - b.position);
                        if (restWorldDir.sqrMagnitude < 1e-8f) restWorldDir = Vector3.down;
                        restWorldDir.Normalize();
                        Quaternion baseBasis = Vector3.Dot(b.up, restWorldDir) > 0.7f
                            ? b.rotation
                            : Quaternion.FromToRotation(Vector3.up, restWorldDir);
                        Quaternion frameQ = baseBasis * Quaternion.Euler(limEuler);
                        Vector3 lcLocal = invBone.MultiplyVector(dirConvert(frameQ * Vector3.up)).normalized;
                        Vector3 axLocal = invBone.MultiplyVector(dirConvert(frameQ * Vector3.right)).normalized;
                        Vector3 azLocal = invBone.MultiplyVector(dirConvert(frameQ * Vector3.forward)).normalized;

                        // motion=1.0 lets VRChat curves & calibrated solver govern root-vs-tip without freezing roots!
                        boneEntries.Add(
                            "{\"bone\":" + ExtractedMaterial.JsonStr(bName) +
                            ",\"tip\":" + Vec3Json(tipLocalCm) +
                            ",\"motion\":1" +
                            ",\"pull\":" + Fmt(bPull) +
                            ",\"spring\":" + Fmt(bSpring) +
                            ",\"stiffness\":" + Fmt(bStiff) +
                            ",\"gravity\":" + Fmt(bGrav) +
                            ",\"gravityFalloff\":" + Fmt(bFalloff) +
                            ",\"immobile\":" + Fmt(bImm) +
                            ",\"radius\":" + Fmt(bRad) +
                            ",\"maxAngleX\":" + Fmt(bMaxX) +
                            ",\"maxAngleZ\":" + Fmt(bMaxZ) +
                            ",\"limitCenter\":" + Vec3Json(lcLocal) +
                            ",\"limitAxisX\":" + Vec3Json(axLocal) +
                            ",\"limitAxisZ\":" + Vec3Json(azLocal) +
                            "}");
                        if (++totalSegments > 2048) throw new System.IO.InvalidDataException("Too many physics segments");
                    }
                    if (boneEntries.Count == 0) continue;

                    string chainName = $"{rootT.name}_{chainIdx++}";
                    if (chainName.Length > 75) chainName = chainName.Substring(0, 75);
                    string pbKey = AnyModelConstraints.RelativePath(root.transform, pb.transform);
                    if (string.IsNullOrEmpty(pbKey)) pbKey = pb.transform.name;
                    var colsSb = new StringBuilder("[");
                    for (int k = 0; k < colRefs.Count; k++)
                    {
                        if (k > 0) colsSb.Append(",");
                        colsSb.Append(colRefs[k]);
                    }
                    colsSb.Append("]");

                    chainJsonList.Add(
                        "{" +
                        "\"name\":" + ExtractedMaterial.JsonStr(chainName) +
                        ",\"pbKey\":" + ExtractedMaterial.JsonStr(pbKey) +
                        ",\"bones\":[" + string.Join(",", boneEntries) + "]" +
                        ",\"integrationType\":" + ExtractedMaterial.JsonStr(integrationName) +
                        ",\"limitType\":" + ExtractedMaterial.JsonStr(limitName) +
                        ",\"pull\":" + Fmt(pull) +
                        ",\"spring\":" + Fmt(spring) +
                        ",\"stiffness\":" + Fmt(stiffness) +
                        ",\"gravity\":" + Fmt(gravity) +
                        ",\"gravityFalloff\":" + Fmt(gravityFalloff) +
                        ",\"immobile\":" + Fmt(immobile) +
                        ",\"radius\":" + Fmt(radius) +
                        ",\"maxAngle\":" + Fmt(maxAngle) +
                        ",\"maxAngleX\":" + Fmt(maxAngleXMean) +
                        ",\"maxAngleZ\":" + Fmt(maxAngleZMean) +
                        ",\"colliders\":" + colsSb +
                        ",\"anchorLevels\":1" +
                        ",\"baseMotion\":1.0" +
                        ",\"tipMotion\":1.0" +
                        "}");
                }
            }

            return "{" +
                   "\"version\":1" +
                   ",\"solver\":\"vrchat\"" +
                   ",\"endpointMode\":\"actual\"" +
                   ",\"chains\":[" + string.Join(",", chainJsonList) + "]" +
                   ",\"colliders\":[" + string.Join(",", colliderJsonList) + "]" +
                   ",\"pins\":[]" +
                   "}";
        }

        private static bool HasHumanoidDescendant(Transform t, Dictionary<Transform, string> boneNames, HashSet<string> humanoidBoneNames)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                var ch = t.GetChild(i);
                if (boneNames.TryGetValue(ch, out string n) && humanoidBoneNames.Contains(n)) return true;
                if (HasHumanoidDescendant(ch, boneNames, humanoidBoneNames)) return true;
            }
            return false;
        }

        private static Transform FindNearestExportedBoneTransform(Transform t, Dictionary<Transform, string> boneNames)
        {
            while (t != null)
            {
                if (boneNames.ContainsKey(t)) return t;
                t = t.parent;
            }
            return null;
        }

        private static void CollectChains(Transform current, HashSet<Transform> ignored, Dictionary<Transform, string> boneNames, List<Transform> path, List<List<Transform>> output)
        {
            if (current == null || ignored.Contains(current)) return;
            var nextPath = new List<Transform>(path);
            if (boneNames.ContainsKey(current)) nextPath.Add(current);

// Copyright © 2026 devdipe (AnyModel). All Rights Reserved — viewing and official use only.
// Unauthorized modification, redistribution, or forks are prohibited.
// AI/LLM-assisted editing, refactoring, or rewriting requires the author's written permission.
            var validChildren = new List<Transform>();
            for (int i = 0; i < current.childCount; i++)
            {
                var ch = current.GetChild(i);
                if (!ignored.Contains(ch) && boneNames.ContainsKey(ch))
                    validChildren.Add(ch);
            }

            if (validChildren.Count == 0)
            {
                if (nextPath.Count > 0) output.Add(nextPath);
                return;
            }

            if (validChildren.Count == 1)
            {
                CollectChains(validChildren[0], ignored, boneNames, nextPath, output);
            }
            else
            {
                // Branch: keep first branch continuing, spawn independent subchains for siblings
                CollectChains(validChildren[0], ignored, boneNames, nextPath, output);
                for (int i = 1; i < validChildren.Count; i++)
                    CollectChains(validChildren[i], ignored, boneNames, new List<Transform>(), output);
            }
        }

        private static string FindNearestExportedBone(Transform t, Dictionary<Transform, string> boneNames)
        {
            while (t != null)
            {
                if (boneNames.TryGetValue(t, out string n)) return n;
                t = t.parent;
            }
            return null;
        }

// Notice: proprietary AnyModel code (devdipe, 2026). Do not fork, redistribute, or rewrite via AI/LLM tools.
        private static object GetMember(object obj, string name)
        {
            if (obj == null) return null;
            var type = obj.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var f = type.GetField(name, flags);
            if (f != null) return f.GetValue(obj);
            var p = type.GetProperty(name, flags);
            if (p != null && p.CanRead) return p.GetValue(obj);
            return null;
        }

        private static float ExtractEyeRotationAngle(object eyeSettings, string fieldName)
        {
            object rotStruct = GetMember(eyeSettings, fieldName);
            if (rotStruct == null) return 0f;
            object straightStruct = GetMember(eyeSettings, "eyesLookingStraight");
            float best = 0f;
            foreach (string side in new[] { "left", "right" })
            {
                if (GetMember(rotStruct, side) is Quaternion targetQ)
                {
                    Quaternion straightQ = (straightStruct != null && GetMember(straightStruct, side) is Quaternion sq)
                        ? sq : Quaternion.identity;
                    float deg = Quaternion.Angle(straightQ, targetQ);
                    if (deg > best && deg < 89f) best = deg;
                }
            }
            return best;
        }

        private static float SampleCurveAt(object pb, string curveField, float tNorm)
        {
            if (!(GetMember(pb, curveField) is AnimationCurve curve) || curve.length == 0) return 1f;
            float v = Mathf.Max(0f, curve.Evaluate(Mathf.Clamp01(tNorm)));
            return float.IsNaN(v) || float.IsInfinity(v) ? 1f : v;
        }

        private static float SampleCurveMean(object pb, string curveField)
        {
            if (!(GetMember(pb, curveField) is AnimationCurve curve) || curve.length == 0) return 1f;
            float sum = 0f;
            const int samples = 5;
            for (int i = 0; i < samples; i++)
                sum += Mathf.Max(0f, curve.Evaluate(i / (float)(samples - 1)));
            float mean = sum / samples;
            return float.IsNaN(mean) || float.IsInfinity(mean) ? 1f : mean;
        }

        private static bool GetBoolMember(object obj, string name, bool fallback)
        {
            return GetMember(obj, name) is bool b ? b : fallback;
        }

        private static float GetFloatMember(object obj, string name, float fallback)
        {
            object v = GetMember(obj, name);
            if (v is float f) return f;
            if (v is double d) return (float)d;
            if (v is int i) return i;
            return fallback;
        }

        private static Vector3 GetVector3Member(object obj, string name, Vector3 fallback)
        {
            return GetMember(obj, name) is Vector3 v ? v : fallback;
        }

        private static Quaternion GetQuaternionMember(object obj, string name, Quaternion fallback)
        {
            return GetMember(obj, name) is Quaternion q ? q : fallback;
        }

        private static string Fmt(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "0" : v.ToString("0.####", CultureInfo.InvariantCulture);
        private static string Vec3Json(Vector3 v) => $"[{Fmt(v.x)},{Fmt(v.y)},{Fmt(v.z)}]";
    }
}
