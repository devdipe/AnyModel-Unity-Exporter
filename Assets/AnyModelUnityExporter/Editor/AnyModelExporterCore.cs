// © 2026 devdipe — AnyModel. Viewing and official use only; no AI/LLM modifications without permission.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace AnyModel.UnityExporter
{
    public sealed class AnyModelExportOptions
    {
        public string AvatarName = "";
        public string OutputPath = "";
        public float TargetHeight = 1.58f;
        public int MaxTextureSize = 2048;
        public bool ExportPhysics = true;
        public bool ExportFaceAndMorphs = true;
        public bool ExportShaderSettings = true;
        public bool ExportHybridCustomShaders = true;
        public bool ForceCustomGlslForAll = false;
        public bool ExportAnimatorAndMenu = true;
        public bool RunNdmfAndVrcFury = true;
        public bool IncludeInactiveMeshes = false;
        public bool RenderPortraitIcon = true;
        public Texture2D CustomIcon = null;
    }

    public sealed class AnyModelExportResult
    {
        public string OutputPath;
        public int BoneCount;
        public int ChunkCount;
        public int TriangleCount;
        public int TextureCount;
        public int MorphCount;
        public int PhysBoneCount;
        public int ColliderCount;
        public int AnimatorLayers;
        public int AnimatorActions;
        public int WheelItems;
        public int CustomShaderCount;
        public int ShaderParityPercent = 100;
    }

    internal static class AnyModelExporterCore
    {
        private static readonly string[] RequiredBones =
        {
            "Hips", "Spine", "Head",
            "LeftUpperArm", "LeftLowerArm", "LeftHand",
            "RightUpperArm", "RightLowerArm", "RightHand",
            "LeftUpperLeg", "LeftLowerLeg", "LeftFoot",
            "RightUpperLeg", "RightLowerLeg", "RightFoot"
        };

        private sealed class MorphTargetData
        {
            public string Id;
            public string Name;
            public string MeshName;
            public string KeyName;
            public float Min = 0f;
            public float Max = 1f;
            public float BaseWeight = 0f;
            public readonly Dictionary<int, List<(int vertexIndex, Vector3 dp, Vector3 dn)>> Parts = new Dictionary<int, List<(int, Vector3, Vector3)>>();
        }

        private sealed class ChunkData
        {
            public string MeshName;
            public string TextureName;
            public byte[] VertexBytes;
            public int VertexCount;
        }

        public static AnyModelExportResult Export(GameObject avatarRoot, AnyModelExportOptions options)
        {
            if (avatarRoot == null) throw new InvalidOperationException("No avatar GameObject selected.");
            var swTotal = System.Diagnostics.Stopwatch.StartNew();
            double tPre = 0;

            GameObject tempClone = null;
            GameObject workRoot = avatarRoot;
            if (options.RunNdmfAndVrcFury && HasAnyModularPreprocessor(avatarRoot))
            {
                tempClone = UnityEngine.Object.Instantiate(avatarRoot);
                tempClone.name = avatarRoot.name;
                tempClone.hideFlags = HideFlags.DontSave;
                tempClone.SetActive(true);
                try
                {
                    var swPre = System.Diagnostics.Stopwatch.StartNew();
                    TryRunAvatarPreprocessors(tempClone);
                    tPre = swPre.Elapsed.TotalSeconds;
                    workRoot = tempClone;
                }
                catch (Exception ex)
                {
                    if(tempClone)UnityEngine.Object.DestroyImmediate(tempClone);
                    throw new InvalidOperationException("Avatar preprocessing failed: " + ex.GetBaseException().Message, ex);
                }
            }

            try
            {
                // Humanoid sampling can reset the root to the origin. Derive both
                // rest and sampled transforms in the same isolated scene frame.
                if (options.ExportAnimatorAndMenu)
                {
                    if (tempClone == null)
                    {
                        tempClone = UnityEngine.Object.Instantiate(avatarRoot);
                        tempClone.name = avatarRoot.name;
                        tempClone.hideFlags = HideFlags.DontSave;
                        workRoot = tempClone;
                    }
                    workRoot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    workRoot.SetActive(true);
                }
                var exportRes = ExportProcessed(workRoot, options);
                Debug.Log($"AnyModel Export done in {swTotal.Elapsed.TotalSeconds:0.00}s (preprocess={tPre:0.00}s, meshes={exportRes.ChunkCount}, tris={exportRes.TriangleCount}, tex={exportRes.TextureCount}, parity={exportRes.ShaderParityPercent}%) -> {exportRes.OutputPath}");
                return exportRes;
            }
            finally
            {
                if (tempClone != null)
                {
                    var toDestroy = tempClone;
                    toDestroy.SetActive(false);
                    toDestroy.hideFlags = HideFlags.HideAndDontSave;
                    UnityEditor.EditorApplication.delayCall += () =>
                    {
                        if (toDestroy != null) UnityEngine.Object.DestroyImmediate(toDestroy);
                    };
                }
            }
        }

        private static bool HasAnyModularPreprocessor(GameObject root)
        {
            // If VRChat SDK build callbacks or NDMF AvatarProcessor exist in this project and this is a VRC avatar,
            // ALWAYS run the real Unity/VRChat preprocessing pipeline so Modular Avatar, VRCFury, AAO,
            // TexTransTool, FaceEmo, d4rkAvatarOptimizer, and all custom NDMF/IVRCSDK plugins execute universally.
            bool hasPipeline = false;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm.GetType("VRC.SDKBase.Editor.BuildPipeline.VRCBuildPipelineCallbacks") != null
                    || asm.GetType("nadena.dev.ndmf.AvatarProcessor") != null)
                {
                    hasPipeline = true;
                    break;
                }
            }
            if (!hasPipeline) return false;
            return AnyModelVrcExtractor.FindDescriptor(root) != null;
        }

/* [devdipe / AnyModel] Unauthorized edits, forks, or automated LLM refactoring are not permitted. */
        private static void TryRunAvatarPreprocessors(GameObject clone)
        {
            // 1. Prefer VRChat SDK's unified VRCBuildPipelineCallbacks.OnPreprocessAvatar(GameObject)
            //    which automatically runs NDMF (Modular Avatar, AAO, lilToon) AND VRCFury in exact upload order!
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type cbType = asm.GetType("VRC.SDKBase.Editor.BuildPipeline.VRCBuildPipelineCallbacks");
                if (cbType != null)
                {
                    var m = cbType.GetMethod("OnPreprocessAvatar",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
                        null, new[] { typeof(GameObject) }, null);
                    if (m != null)
                    {
                        Debug.Log($"[AnyModel] Running VRCBuildPipelineCallbacks.OnPreprocessAvatar (Modular Avatar / NDMF / VRCFury) on '{clone.name}'...");
                        string firstError = null;
                        void Capture(string text,string trace,LogType type)
                        {
                            if(firstError==null && (type==LogType.Error||type==LogType.Exception||type==LogType.Assert))firstError=text;
                        }
                        Application.logMessageReceived += Capture;
                        try {
                            if(m.Invoke(null,new object[]{clone}) is bool success && !success)
                                throw new InvalidOperationException(firstError ?? "VRChat SDK rejected the avatar. See the first preprocessing error in the Unity Console.");
                        } finally { Application.logMessageReceived -= Capture; }
                        return;
                    }
                }
            }

            // 2. Fallback: directly call nadena.dev.ndmf.AvatarProcessor.ProcessAvatar(GameObject)
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type apType = asm.GetType("nadena.dev.ndmf.AvatarProcessor");
                if (apType != null)
                {
                    var m = apType.GetMethod("ProcessAvatar",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static,
                        null, new[] { typeof(GameObject) }, null);
                    if (m != null)
                    {
                        Debug.Log($"[AnyModel] Running nadena.dev.ndmf.AvatarProcessor.ProcessAvatar on '{clone.name}'...");
                        string firstError = null;
                        void Capture(string text,string trace,LogType type)
                        {
                            if(firstError==null && (type==LogType.Error||type==LogType.Exception||type==LogType.Assert))firstError=text;
                        }
                        Application.logMessageReceived += Capture;
                        try {
                            if(m.Invoke(null,new object[]{clone}) is bool success && !success)
                                throw new InvalidOperationException(firstError ?? "VRChat SDK rejected the avatar. See the first preprocessing error in the Unity Console.");
                        } finally { Application.logMessageReceived -= Capture; }
                        return;
                    }
                }
            }
        }

        private static AnyModelExportResult ExportProcessed(GameObject avatarRoot, AnyModelExportOptions options)
        {
            var animator = Array.Find(avatarRoot.GetComponentsInChildren<Animator>(true),
                a=>a.avatar!=null && a.avatar.isValid && a.isHuman);
            if (animator == null || !animator.isHuman)
                throw new InvalidOperationException("Avatar must have a Humanoid Animator (Rig -> Humanoid).");

            var faceInfo = AnyModelVrcExtractor.ExtractFaceInfo(avatarRoot, animator);

            // 1. Collect Humanoid canonical bone mapping
            var canonicalToTransform = new Dictionary<string, Transform>(StringComparer.Ordinal);
            var transformToCanonical = new Dictionary<Transform, string>();
            foreach (HumanBodyBones hb in Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (hb == HumanBodyBones.LastBone) continue;
                string cname = hb.ToString();
                Transform t = animator.GetBoneTransform(hb);
                if (t != null && !transformToCanonical.ContainsKey(t))
                {
                    canonicalToTransform[cname] = t;
                    transformToCanonical[t] = cname;
                }
            }
            if (faceInfo.LeftEye != null && !transformToCanonical.ContainsKey(faceInfo.LeftEye))
            {
                canonicalToTransform["LeftEye"] = faceInfo.LeftEye;
                transformToCanonical[faceInfo.LeftEye] = "LeftEye";
            }
            if (faceInfo.RightEye != null && !transformToCanonical.ContainsKey(faceInfo.RightEye))
            {
                canonicalToTransform["RightEye"] = faceInfo.RightEye;
                transformToCanonical[faceInfo.RightEye] = "RightEye";
            }

            foreach (string req in RequiredBones)
            {
                if (!canonicalToTransform.ContainsKey(req))
                    throw new InvalidOperationException($"Missing required Humanoid bone: {req}");
            }

            Transform hipsT = canonicalToTransform["Hips"];
            Transform leftArmT = canonicalToTransform["LeftUpperArm"];
            Transform rightArmT = canonicalToTransform["RightUpperArm"];

            // 2. Collect renderers (include inactive meshes when exporting FX Animator so clothing/hair toggles work!)
            bool includeInactive = options.IncludeInactiveMeshes || options.ExportAnimatorAndMenu;
            var smrs = new List<SkinnedMeshRenderer>();
            var staticMrs = new List<MeshRenderer>();
            foreach (var smr in avatarRoot.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive))
            {
                if (smr.sharedMesh == null) continue;
                if (!includeInactive && (!smr.gameObject.activeInHierarchy || !smr.enabled)) continue;
                smrs.Add(smr);
            }
            foreach (var mr in avatarRoot.GetComponentsInChildren<MeshRenderer>(includeInactive))
            {
                if (!includeInactive && (!mr.gameObject.activeInHierarchy || !mr.enabled)) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                staticMrs.Add(mr);
            }
            if (smrs.Count == 0 && staticMrs.Count == 0)
                throw new InvalidOperationException("No active meshes found on avatar.");

            // 3. Gather all needed bones (Humanoid + SkinnedMesh bones + PhysBones + Colliders + Static mesh parents)
            var boneSet = new HashSet<Transform>();
            void AddWithAncestorsToHips(Transform t)
            {
                while (t != null && t != avatarRoot.transform && t != avatarRoot.transform.parent)
                {
                    boneSet.Add(t);
                    if (t == hipsT) break;
                    t = t.parent;
                }
            }

            var constraints = AnyModelConstraints.Collect(avatarRoot, AddWithAncestorsToHips);
            foreach (var t in canonicalToTransform.Values) AddWithAncestorsToHips(t);
            foreach (var smr in smrs)
            {
                if (smr.bones != null && smr.bones.Length > 0)
                {
                    foreach (var b in smr.bones)
                        if (b != null) AddWithAncestorsToHips(b);
                }
                else
                {
                    AddWithAncestorsToHips(smr.transform);
                }
            }
            foreach (var mr in staticMrs) AddWithAncestorsToHips(mr.transform);

            var physBones = options.ExportPhysics ? AnyModelVrcExtractor.FindPhysBones(avatarRoot) : new List<Component>();
            var physColliders = options.ExportPhysics ? AnyModelVrcExtractor.FindPhysBoneColliders(avatarRoot) : new List<Component>();
            foreach (var pb in physBones)
            {
                Transform pbRoot = AnyModelVrcExtractor.GetRootTransform(pb);
                if (pbRoot != null)
                {
                    AddWithAncestorsToHips(pbRoot);
                    AddSubtree(pbRoot, boneSet, 24, AnyModelVrcExtractor.GetIgnoredTransforms(pb));
                }
            }
            foreach (var col in physColliders)
            {
                Transform colRoot = AnyModelVrcExtractor.GetRootTransform(col);
                if (colRoot != null) AddWithAncestorsToHips(colRoot);
            }
            foreach (var ct in AnyModelVrcExtractor.FindContacts(avatarRoot))
            {
                Transform ctRoot = AnyModelVrcExtractor.GetRootTransform(ct);
                if (ctRoot != null) AddWithAncestorsToHips(ctRoot);
            }

            // Build topologically ordered bone list rooted at Hips (and any parent above Hips inside avatarRoot)
            var bones = new List<Transform>();
            var boneIndex = new Dictionary<Transform, int>();
            void VisitBone(Transform t)
            {
                if (boneIndex.ContainsKey(t)) return;
                if (t != hipsT)
                {
                    Transform anc = t.parent;
                    while (anc != null)
                    {
                        if (boneSet.Contains(anc))
                        {
                            VisitBone(anc);
                            break;
                        }
                        anc = anc.parent;
                    }
                }
                if (bones.Count >= 2048) throw new InvalidDataException("Avatar exceeds 2048 bones");
                boneIndex[t] = bones.Count;
                bones.Add(t);
            }
            VisitBone(hipsT);
            foreach (var t in canonicalToTransform.Values) VisitBone(t);
            foreach (var t in boneSet) VisitBone(t);

            // Unique bone names (canonical name for humanoid bones, deduplicated name for extras)
            var boneNames = new Dictionary<Transform, string>();
            var usedBoneNames = new HashSet<string>(StringComparer.Ordinal);
            var reservedRoles = new HashSet<string>(Enum.GetNames(typeof(HumanBodyBones)), StringComparer.Ordinal);
            foreach (var b in bones)
            {
                string baseName = transformToCanonical.TryGetValue(b, out string cn) ? cn : SanitizeName(b.name, "Bone");
                string finalName = baseName;
                int suffix = 1;
                while ((cn == null && reservedRoles.Contains(finalName)) || !usedBoneNames.Add(finalName))
                    finalName = $"{baseName}_{suffix++}";
                boneNames[b] = finalName;
            }

            // 4. Compute normalized AnyModel coordinate conversion (Unity LH meters -> AnyModel RH cm)
            // Compute exact world bounds from currently ACTIVE skinned/static meshes so inactive props/chairs never distort height.
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            void MeasureBounds(bool activeOnly)
            {
                foreach (var smr in smrs)
                {
                    if (activeOnly && (!smr.gameObject.activeInHierarchy || !smr.enabled)) continue;
                    var baked = new Mesh();
                    try
                    {
                        smr.BakeMesh(baked, true);
                        var bv = baked.vertices;
                        var l2w = smr.transform.localToWorldMatrix;
                        for (int i = 0; i < bv.Length; i++)
                        {
                            float wy = l2w.MultiplyPoint3x4(bv[i]).y;
                            if (wy < minY) minY = wy;
                            if (wy > maxY) maxY = wy;
                        }
                    }
                    finally { UnityEngine.Object.DestroyImmediate(baked); }
                }
                foreach (var mr in staticMrs)
                {
                    if (activeOnly && (!mr.gameObject.activeInHierarchy || !mr.enabled)) continue;
                    Bounds b = mr.bounds;
                    minY = Mathf.Min(minY, b.min.y);
                    maxY = Mathf.Max(maxY, b.max.y);
                }
            }
            MeasureBounds(true);
            if (!float.IsFinite(minY) || !float.IsFinite(maxY) || (maxY - minY) < 0.05f)
            {
                minY = float.PositiveInfinity;
                maxY = float.NegativeInfinity;
                MeasureBounds(false);
            }
            if (!float.IsFinite(minY) || !float.IsFinite(maxY) || (maxY - minY) < 0.05f)
            {
                minY = avatarRoot.transform.position.y;
                maxY = minY + 1.58f;
            }

            float measuredHeight = maxY - minY;
            float targetH = options.TargetHeight > 0.05f
                ? Mathf.Clamp(options.TargetHeight, 0.3f, 3.0f)
                : Mathf.Clamp(measuredHeight, 0.3f, 3.0f);
            float factor = (targetH * 100f) / measuredHeight;

            // Right = RightUpperArm - LeftUpperArm projected horizontally
            Vector3 right = rightArmT.position - leftArmT.position;
            right.y = 0f;
            if (right.sqrMagnitude < 1e-6f) right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.up;
            // In Unity Left-Handed: Cross(right, up) = +Z (FRONT), Cross(up, right) = -Z (BACK).
            // In Right-Handed AnyModel: +X = right, +Y = up, +Z = back (avatar faces -Z).
            Vector3 back = Vector3.Cross(up, right).normalized;
            Vector3 origin = new Vector3(hipsT.position.x, minY, hipsT.position.z);

            Vector3 WorldPointToEngine(Vector3 p)
            {
                Vector3 d = p - origin;
                return new Vector3(Vector3.Dot(d, right) * factor, Vector3.Dot(d, up) * factor, Vector3.Dot(d, back) * factor);
            }

            Vector3 WorldDirToEngine(Vector3 dir)
            {
                Vector3 v = new Vector3(Vector3.Dot(dir, right), Vector3.Dot(dir, up), Vector3.Dot(dir, back));
                return v.sqrMagnitude > 1e-10f ? v.normalized : Vector3.up;
            }

            // Build 4x4 basis matrix M_worldToEngine (note: det < 0 because LH -> RH)
            Matrix4x4 basis4 = Matrix4x4.zero;
            basis4.SetRow(0, new Vector4(right.x, right.y, right.z, 0f));
            basis4.SetRow(1, new Vector4(up.x, up.y, up.z, 0f));
            basis4.SetRow(2, new Vector4(back.x, back.y, back.z, 0f));
            basis4.SetRow(3, new Vector4(0f, 0f, 0f, 1f));

            Matrix4x4 worldToEngine = Matrix4x4.Scale(new Vector3(factor, factor, factor)) * basis4 * Matrix4x4.Translate(-origin);
            // Reflection matrix to keep bone local frames right-handed (det = +1)
            Matrix4x4 flipZ = Matrix4x4.Scale(new Vector3(1f, 1f, -1f));

            // 5. Compute bone globalRest and localRest 3x4 row-major matrices
            var globalMats = new Matrix4x4[bones.Count];
            var localMats = new Matrix4x4[bones.Count];
            var parentIndices = new int[bones.Count];

            for (int i = 0; i < bones.Count; i++)
            {
                Transform b = bones[i];
                int pIdx = -1;
                if (b != hipsT)
                {
                    Transform p = b.parent;
                    while (p != null)
                    {
                        if (boneIndex.TryGetValue(p, out int found) && found < i) { pIdx = found; break; }
                        p = p.parent;
                    }
                }
                parentIndices[i] = pIdx;

                // Pure rigid bone transform in engine space (orthonormal right-handed rotation + scaled translation)
                Matrix4x4 rotInWorld = Matrix4x4.TRS(Vector3.zero, b.rotation, Vector3.one);
                Matrix4x4 rotEngine = basis4 * rotInWorld * flipZ;
                // Ensure orthonormal 3x3
                Vector3 c0 = new Vector3(rotEngine.m00, rotEngine.m10, rotEngine.m20).normalized;
                Vector3 c1 = new Vector3(rotEngine.m01, rotEngine.m11, rotEngine.m21).normalized;
                Vector3 c2 = Vector3.Cross(c0, c1).normalized;
                c1 = Vector3.Cross(c2, c0).normalized;

                Vector3 posEngine = WorldPointToEngine(b.position);
                Matrix4x4 g = Matrix4x4.identity;
                g.m00 = c0.x; g.m01 = c1.x; g.m02 = c2.x; g.m03 = posEngine.x;
                g.m10 = c0.y; g.m11 = c1.y; g.m12 = c2.y; g.m13 = posEngine.y;
                g.m20 = c0.z; g.m21 = c1.z; g.m22 = c2.z; g.m23 = posEngine.z;
                globalMats[i] = g;
            }

            for (int i = 0; i < bones.Count; i++)
            {
                localMats[i] = parentIndices[i] >= 0 ? globalMats[parentIndices[i]].inverse * globalMats[i] : globalMats[i];
            }

            // 6. Export Meshes, Materials, Textures, Shaders, and BlendShapes
            var texBank = new AnyModelTextureBank(options.MaxTextureSize);
            var shaderBank = new AnyModelShaderBank();
            var extractedMaterials = new Dictionary<string, ExtractedMaterial>(StringComparer.Ordinal);
            var slotKeysByRendererSub = new Dictionary<(Renderer renderer, int submesh), string>();
            var swapMatKeys = new Dictionary<Material, string>();
            var chunks = new List<ChunkData>();
            AnyModelAnimatorExtractor.RendererNames.Clear();
            var visibility = new Dictionary<string, bool>(StringComparer.Ordinal);
            var morphTargets = new List<MorphTargetData>();
            var morphIdMap = new Dictionary<(string mesh, string key), string>();
            var bakedMorphWeights = new Dictionary<(string mesh, string key), float>();
            int hipsIdx = boneIndex[hipsT];
            int totalVertices = 0;

            foreach (var smr in smrs)
            {
                Mesh mesh = smr.sharedMesh;
                string meshName = AnyModelAnimatorExtractor.UniqueRenderer(smr,SanitizeName(smr.name, "Mesh"),visibility);
                visibility[meshName] = smr.gameObject.activeInHierarchy && smr.enabled;

                Vector3[] verts = (Vector3[])mesh.vertices.Clone();
                Vector3[] norms = (normsExists(mesh) ? (Vector3[])mesh.normals.Clone() : new Vector3[verts.Length]);
                if (!normsExists(mesh)) for (int i = 0; i < norms.Length; i++) norms[i] = Vector3.up;
                Vector2[] uvs = mesh.uv;
                BoneWeight[] bws = mesh.boneWeights;
                Matrix4x4[] bindposes = mesh.bindposes;
                Transform[] smrBones = smr.bones;

                // Bake currently active BlendShape weights from the Unity scene directly into the base rest mesh
                var bakedWeights = new float[mesh.blendShapeCount];
                if (mesh.blendShapeCount > 0)
                {
                    var tmpDv = new Vector3[verts.Length];
                    var tmpDn = new Vector3[verts.Length];
                    var tmpDt = new Vector3[verts.Length];
                    for (int bs = 0; bs < mesh.blendShapeCount; bs++)
                    {
                        int fc = mesh.GetBlendShapeFrameCount(bs);
                        if (fc <= 0) continue;
                        float frameWeight = mesh.GetBlendShapeFrameWeight(bs, fc - 1);
                        float denom = Mathf.Abs(frameWeight) > 1e-4f ? frameWeight : 100f;
                        float w = smr.GetBlendShapeWeight(bs) / denom;
                        bakedWeights[bs] = w;
                        if (Mathf.Abs(w) <= 0.0005f) continue;
                        mesh.GetBlendShapeFrameVertices(bs, fc - 1, tmpDv, tmpDn, tmpDt);
                        for (int v = 0; v < verts.Length; v++)
                        {
                            verts[v] += tmpDv[v] * w;
                            norms[v] += tmpDn[v] * w;
                        }
                    }
                    for (int v = 0; v < norms.Length; v++)
                        if (norms[v].sqrMagnitude > 1e-10f) norms[v].Normalize();
                }

                // Evaluate current world-space vertex positions & normals via skinning (or localToWorld if unskinned)
                bool hasSkin = smrBones != null && smrBones.Length > 0 && bws != null && bws.Length == verts.Length && bindposes != null && bindposes.Length == smrBones.Length;
                Matrix4x4[] skinMats = null;
                if (hasSkin)
                {
                    skinMats = new Matrix4x4[smrBones.Length];
                    for (int bi = 0; bi < smrBones.Length; bi++)
                    {
                        Transform bt = smrBones[bi];
                        skinMats[bi] = bt != null ? (bt.localToWorldMatrix * bindposes[bi]) : smr.transform.localToWorldMatrix;
                    }
                }

                var engPos = new Vector3[verts.Length];
                var engNorm = new Vector3[verts.Length];
                var skinBoneIds = new ushort[verts.Length * 4];
                var skinWeights = new byte[verts.Length * 4];

                int unskinnedAttachBone = hipsIdx;
                if (!hasSkin)
                {
                    Transform p = smr.transform;
                    while (p != null)
                    {
                        if (boneIndex.TryGetValue(p, out int bi)) { unskinnedAttachBone = bi; break; }
                        p = p.parent;
                    }
                }

                for (int v = 0; v < verts.Length; v++)
                {
                    Vector3 wp, wn;
                    Vector3 srcN = (norms != null && norms.Length == verts.Length) ? norms[v] : Vector3.up;
                    if (hasSkin)
                    {
                        BoneWeight bw = bws[v];
                        Matrix4x4 m = ZeroMat();
                        AccumMat(ref m, skinMats[bw.boneIndex0], bw.weight0);
                        AccumMat(ref m, skinMats[bw.boneIndex1], bw.weight1);
                        AccumMat(ref m, skinMats[bw.boneIndex2], bw.weight2);
                        AccumMat(ref m, skinMats[bw.boneIndex3], bw.weight3);
                        wp = m.MultiplyPoint3x4(verts[v]);
                        wn = m.MultiplyVector(srcN);

                        QuantizeWeights(bw, smrBones, boneIndex, hipsIdx, skinBoneIds, skinWeights, v * 4);
                    }
                    else
                    {
                        wp = smr.transform.localToWorldMatrix.MultiplyPoint3x4(verts[v]);
                        wn = smr.transform.localToWorldMatrix.MultiplyVector(srcN);
                        skinBoneIds[v * 4] = (ushort)unskinnedAttachBone;
                        skinWeights[v * 4] = 255;
                    }
                    engPos[v] = WorldPointToEngine(wp);
                    engNorm[v] = WorldDirToEngine(wn);
                }

// Notice: proprietary AnyModel code (devdipe, 2026). Do not fork, redistribute, or rewrite via AI/LLM tools.
                // Pre-extract BlendShapes for this mesh
                var meshMorphIndices = new List<(int morphIdx, Vector3[] dp, Vector3[] dn)>();
                if (options.ExportFaceAndMorphs && mesh.blendShapeCount > 0)
                {
                    int bsCount = mesh.blendShapeCount;
                    var deltaV = new Vector3[verts.Length];
                    var deltaN = new Vector3[verts.Length];
                    var deltaT = new Vector3[verts.Length];

                    for (int bs = 0; bs < bsCount; bs++)
                    {
                        int frameCount = mesh.GetBlendShapeFrameCount(bs);
                        if (frameCount <= 0) continue;
                        mesh.GetBlendShapeFrameVertices(bs, frameCount - 1, deltaV, deltaN, deltaT);

                        bool nonEmpty = false;
                        for (int v = 0; v < verts.Length; v++)
                        {
                            if (deltaV[v].sqrMagnitude > 1e-10f) { nonEmpty = true; break; }
                        }
                        if (!nonEmpty) continue;

                        string keyName = mesh.GetBlendShapeName(bs);
                        string tid = MorphTargetId(meshName, keyName);
                        var engDp = new Vector3[verts.Length];
                        var engDn = new Vector3[verts.Length];
                        for (int v = 0; v < verts.Length; v++)
                        {
                            if (deltaV[v].sqrMagnitude <= 1e-10f) continue;
                            Vector3 wd, wdn;
                            if (hasSkin)
                            {
                                BoneWeight bw = bws[v];
                                Matrix4x4 m = ZeroMat();
                                AccumMat(ref m, skinMats[bw.boneIndex0], bw.weight0);
                                AccumMat(ref m, skinMats[bw.boneIndex1], bw.weight1);
                                AccumMat(ref m, skinMats[bw.boneIndex2], bw.weight2);
                                AccumMat(ref m, skinMats[bw.boneIndex3], bw.weight3);
                                wd = m.MultiplyVector(deltaV[v]);
                                wdn = m.MultiplyVector(deltaN[v]);
                            }
                            else
                            {
                                wd = smr.transform.localToWorldMatrix.MultiplyVector(deltaV[v]);
                                wdn = smr.transform.localToWorldMatrix.MultiplyVector(deltaN[v]);
                            }
                            engDp[v] = new Vector3(Vector3.Dot(wd, right) * factor, Vector3.Dot(wd, up) * factor, Vector3.Dot(wd, back) * factor);
                            engDn[v] = new Vector3(Vector3.Dot(wdn, right), Vector3.Dot(wdn, up), Vector3.Dot(wdn, back));
                        }

                        var mt = new MorphTargetData
                        {
                            Id = tid,
                            Name = keyName,
                            MeshName = meshName,
                            KeyName = keyName,
                            Min = -1f,
                            Max = 1f,
                            BaseWeight = 0f
                        };
                        int mIdx = morphTargets.Count;
                        if (morphTargets.Count >= 2048) throw new InvalidDataException("Avatar exceeds 2048 morph targets");
                        morphTargets.Add(mt);
                        morphIdMap[(meshName, keyName)] = tid;
                        bakedMorphWeights[(meshName, keyName)] = bakedWeights[bs];
                        meshMorphIndices.Add((mIdx, engDp, engDn));
                    }
                }

                // Emit one chunk per submesh
                Material[] mats = smr.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    int[] tris = mesh.GetTriangles(sub);
                    if (tris == null || tris.Length < 3) continue;

                    // A submesh without a renderer slot must not gain an opaque white material.
                    if (mats == null || sub >= mats.Length || mats[sub] == null) continue;
                    Material mat = mats[sub];
                    var em = AnyModelMaterialExtractor.Extract(mat, texBank, options.ExportShaderSettings);
                    string matKey = "slot_" + chunks.Count.ToString(CultureInfo.InvariantCulture);
                    slotKeysByRendererSub[(smr, sub)] = matKey;
                    if (options.ExportShaderSettings)
                        AnyModelCustomShaderExporter.AnalyzeAndAttachHybrid(mat, em, matKey, texBank, shaderBank, options.ExportHybridCustomShaders, options.ForceCustomGlslForAll);
                    extractedMaterials[matKey] = em;

                    int chunkIndex = chunks.Count;
                    var ms = new MemoryStream(tris.Length * 44);
                    var bw = new BinaryWriter(ms);

                    for (int t = 0; t + 2 < tris.Length; t += 3)
                    {
                        // Flip triangle winding (0, 2, 1) to match LH -> RH reflection
                        int[] order = { tris[t], tris[t + 2], tris[t + 1] };
                        for (int c = 0; c < 3; c++)
                        {
                            int vi = order[c];
                            int outVertIdx = t + c;
                            Vector3 p = engPos[vi];
                            Vector3 n = engNorm[vi];
                            Vector2 uv = (uvs != null && uvs.Length == verts.Length) ? uvs[vi] : Vector2.zero;

                            bw.Write(p.x); bw.Write(p.y); bw.Write(p.z);
                            bw.Write(n.x); bw.Write(n.y); bw.Write(n.z);
                            bw.Write(uv.x); bw.Write(1f - uv.y);

                            int bOff = vi * 4;
                            bw.Write(skinBoneIds[bOff]);
                            bw.Write(skinBoneIds[bOff + 1]);
                            bw.Write(skinBoneIds[bOff + 2]);
                            bw.Write(skinBoneIds[bOff + 3]);
                            bw.Write(skinWeights[bOff]);
                            bw.Write(skinWeights[bOff + 1]);
                            bw.Write(skinWeights[bOff + 2]);
                            bw.Write(skinWeights[bOff + 3]);

                            if (meshMorphIndices.Count > 0)
                            {
                                foreach (var (mIdx, dpArr, dnArr) in meshMorphIndices)
                                {
                                    Vector3 dp = dpArr[vi];
                                    if (dp.sqrMagnitude > 1e-4f)
                                    {
                                        var mt = morphTargets[mIdx];
                                        if (!mt.Parts.TryGetValue(chunkIndex, out var rows))
                                        {
                                            rows = new List<(int, Vector3, Vector3)>();
                                            mt.Parts[chunkIndex] = rows;
                                        }
                                        rows.Add((outVertIdx, dp, dnArr[vi]));
                                    }
                                }
                            }
                        }
                    }

                    chunks.Add(new ChunkData
                    {
                        MeshName = meshName,
                        TextureName = em.AlbedoFileName,
                        VertexBytes = ms.ToArray(),
                        VertexCount = tris.Length
                    });
                    totalVertices += tris.Length;
                }
            }

            // Static MeshRenderers attached to bones (glasses, hairpins, props)
            foreach (var mr in staticMrs)
            {
                var mf = mr.GetComponent<MeshFilter>();
                Mesh mesh = mf.sharedMesh;
                string meshName = AnyModelAnimatorExtractor.UniqueRenderer(mr,SanitizeName(mr.name, "Prop"),visibility);
                visibility[meshName] = mr.gameObject.activeInHierarchy && mr.enabled;

                int attachBone = hipsIdx;
                Transform p = mr.transform;
                while (p != null)
                {
                    if (boneIndex.TryGetValue(p, out int bi)) { attachBone = bi; break; }
                    p = p.parent;
                }

                Vector3[] verts = mesh.vertices;
                Vector3[] norms = mesh.normals;
                Vector2[] uvs = mesh.uv;
                Material[] mats = mr.sharedMaterials;

                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    int[] tris = mesh.GetTriangles(sub);
                    if (tris == null || tris.Length < 3) continue;

                    // A submesh without a renderer slot must not gain an opaque white material.
                    if (mats == null || sub >= mats.Length || mats[sub] == null) continue;
                    Material mat = mats[sub];
                    var em = AnyModelMaterialExtractor.Extract(mat, texBank, options.ExportShaderSettings);
                    string matKey = "slot_" + chunks.Count.ToString(CultureInfo.InvariantCulture);
                    slotKeysByRendererSub[(mr, sub)] = matKey;
                    if (options.ExportShaderSettings)
                        AnyModelCustomShaderExporter.AnalyzeAndAttachHybrid(mat, em, matKey, texBank, shaderBank, options.ExportHybridCustomShaders, options.ForceCustomGlslForAll);
                    extractedMaterials[matKey] = em;

                    var ms = new MemoryStream(tris.Length * 44);
                    var bw = new BinaryWriter(ms);
                    for (int t = 0; t + 2 < tris.Length; t += 3)
                    {
                        int[] order = { tris[t], tris[t + 2], tris[t + 1] };
                        for (int c = 0; c < 3; c++)
                        {
                            int vi = order[c];
                            Vector3 wp = mr.transform.localToWorldMatrix.MultiplyPoint3x4(verts[vi]);
                            Vector3 wn = mr.transform.localToWorldMatrix.MultiplyVector((norms != null && norms.Length == verts.Length) ? norms[vi] : Vector3.up);
                            Vector3 ep = WorldPointToEngine(wp);
                            Vector3 en = WorldDirToEngine(wn);
                            Vector2 uv = (uvs != null && uvs.Length == verts.Length) ? uvs[vi] : Vector2.zero;

                            bw.Write(ep.x); bw.Write(ep.y); bw.Write(ep.z);
                            bw.Write(en.x); bw.Write(en.y); bw.Write(en.z);
                            bw.Write(uv.x); bw.Write(1f - uv.y);
                            bw.Write((ushort)attachBone); bw.Write((ushort)0); bw.Write((ushort)0); bw.Write((ushort)0);
                            bw.Write((byte)255); bw.Write((byte)0); bw.Write((byte)0); bw.Write((byte)0);
                        }
                    }
                    chunks.Add(new ChunkData
                    {
                        MeshName = meshName,
                        TextureName = em.AlbedoFileName,
                        VertexBytes = ms.ToArray(),
                        VertexCount = tris.Length
                    });
                    totalVertices += tris.Length;
                }
            }

            if (chunks.Count == 0)
                throw new InvalidOperationException("No triangles exported.");

            // 7. Build NZM4 binary
            var textureList = new List<string>();
            var texIndexMap = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var c in chunks)
            {
                if (!texIndexMap.ContainsKey(c.TextureName))
                {
                    texIndexMap[c.TextureName] = textureList.Count;
                    textureList.Add(c.TextureName);
                }
            }

            byte[] nzmBytes;
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(Encoding.ASCII.GetBytes("NZM4"));
                bw.Write(bones.Count);
                for (int i = 0; i < bones.Count; i++)
                {
                    WriteShortString(bw, boneNames[bones[i]]);
                    bw.Write(parentIndices[i]);
                    WriteMat3x4(bw, localMats[i]);
                    WriteMat3x4(bw, globalMats[i]);
                }
                bw.Write(textureList.Count);
                foreach (string tn in textureList) WriteShortString(bw, tn);
                bw.Write(chunks.Count);
                foreach (var c in chunks)
                {
                    WriteShortString(bw, c.MeshName);
                    WriteShortString(bw, ""); // shapeVariant
                    bw.Write(texIndexMap[c.TextureName]);
                    bw.Write(c.VertexCount);
                    bw.Write(c.VertexBytes);
                }
                nzmBytes = ms.ToArray();
            }

            // 8. Build AMOR1 morphs.bin
            byte[] morphBytes = null;
            if (morphTargets.Count > 0)
            {
                using (var ms = new MemoryStream())
                using (var bw = new BinaryWriter(ms))
                {
                    bw.Write(Encoding.ASCII.GetBytes("AMOR1"));
                    bw.Write(morphTargets.Count);
                    foreach (var mt in morphTargets)
                    {
                        WriteIntString(bw, mt.Id);
                        WriteIntString(bw, mt.Name);
                        WriteIntString(bw, mt.MeshName);
                        WriteIntString(bw, mt.KeyName);
                        bw.Write(mt.Min);
                        bw.Write(mt.Max);
                        bw.Write(mt.BaseWeight);
                        bw.Write(mt.Parts.Count);
                        foreach (var kv in mt.Parts)
                        {
                            bw.Write(kv.Key);
                            bw.Write(kv.Value.Count);
                            foreach (var row in kv.Value)
                            {
                                bw.Write(row.vertexIndex);
                                bw.Write(row.dp.x); bw.Write(row.dp.y); bw.Write(row.dp.z);
                                bw.Write(row.dn.x); bw.Write(row.dn.y); bw.Write(row.dn.z);
                            }
                        }
                    }
                    morphBytes = ms.ToArray();
                }
            }

            // 9. Build face JSON & physics JSON
            var boneGlobalMap = new Dictionary<Transform, Matrix4x4>(bones.Count);
            for (int i = 0; i < bones.Count; i++) boneGlobalMap[bones[i]] = globalMats[i];
            var humanoidNames = new HashSet<string>(canonicalToTransform.Keys, StringComparer.Ordinal);
            string faceJson = options.ExportFaceAndMorphs ? BuildFaceJson(faceInfo, boneNames, morphIdMap) : null;
            string physicsJson = options.ExportPhysics ? AnyModelVrcExtractor.BuildPhysicsJson(avatarRoot, boneNames, boneGlobalMap, humanoidNames, WorldPointToEngine, WorldDirToEngine, factor) : null;
            string contactsJson = AnyModelVrcExtractor.BuildContactsJson(avatarRoot, boneNames, boneGlobalMap, WorldPointToEngine, WorldDirToEngine, factor);

            // 10. Optional Portrait Icon
            byte[] iconBytes = null;
            if (options.CustomIcon != null)
            {
                var iconBank = new AnyModelTextureBank(512);
                string fn = iconBank.ExportTexture(options.CustomIcon, null, Color.white, "icon");
                iconBytes = iconBank.Textures[fn];
            }
            else if (options.RenderPortraitIcon && canonicalToTransform.TryGetValue("Head", out Transform headT))
            {
                iconBytes = RenderHeadPortrait(headT, back, up);
            }

            // 11. Build avatar.json & optional VRChat FX Animator + Expressions Menu
            string displayName = string.IsNullOrWhiteSpace(options.AvatarName) ? avatarRoot.name : options.AvatarName.Trim();
            string slug = MakeSlug(displayName);
            string profileId = "custom_" + slug;

            AnyModelAnimatorExtractor.VisibilityGates.Clear();
            AnyModelAnimatorExtractor.AnimatorExportResult animExport = null;
            if (options.ExportAnimatorAndMenu)
            {
                var exportedMeshSet = new HashSet<string>(visibility.Keys, StringComparer.Ordinal);
                Func<Material, string> registerSwapMaterial = swapMat =>
                {
                    if (swapMat == null) return "";
                    if (swapMatKeys.TryGetValue(swapMat, out string existingKey)) return existingKey;
                    string key = "swap_" + swapMatKeys.Count.ToString(CultureInfo.InvariantCulture);
                    swapMatKeys[swapMat] = key;
                    var emSwap = AnyModelMaterialExtractor.Extract(swapMat, texBank, options.ExportShaderSettings);
                    emSwap.IncludeAlbedoInJson = true;
                    if (options.ExportShaderSettings)
                        AnyModelCustomShaderExporter.AnalyzeAndAttachHybrid(swapMat, emSwap, key, texBank, shaderBank, options.ExportHybridCustomShaders, options.ForceCustomGlslForAll);
                    extractedMaterials[key] = emSwap;
                    return key;
                };
                animExport = AnyModelAnimatorExtractor.Extract(
                    avatarRoot, animator, profileId, exportedMeshSet, morphIdMap, bakedMorphWeights,
                    bones, boneNames, parentIndices, localMats, globalMats, basis4, flipZ, WorldPointToEngine,
                    slotKeysByRendererSub, registerSwapMaterial, constraints);
            }

            AnyModelAnimatorExtractor.RendererNames.Clear();
            var json = new StringBuilder(4096);
            json.Append("{");
            json.Append("\"version\":1");
            json.Append(",\"id\":").Append(ExtractedMaterial.JsonStr(profileId));
            json.Append(",\"name\":").Append(ExtractedMaterial.JsonStr(displayName));
            json.Append(",\"model\":\"model.nzm\"");
            json.Append(",\"height\":").Append(targetH.ToString("0.###", CultureInfo.InvariantCulture));
            json.Append(",\"outline\":false");
            json.Append(",\"source\":{\"application\":\"Unity\",\"version\":").Append(ExtractedMaterial.JsonStr(Application.unityVersion)).Append("}");

            json.Append(",\"constraints\":").Append(AnyModelConstraints.Encode(constraints,boneIndex,factor,basis4));
            json.Append(",\"visibility\":{");
            int viIdx = 0;
            foreach (var kv in visibility)
            {
                if (viIdx++ > 0) json.Append(",");
                json.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":").Append(kv.Value ? "true" : "false");
            }
            json.Append("}");

            json.Append(",\"visibilityGates\":{");
            int groups = 0;
            foreach(var pair in AnyModelAnimatorExtractor.VisibilityGates)
            {
                if(groups++ > 0) json.Append(",");
                json.Append(ExtractedMaterial.JsonStr(pair.Key)).Append(":{");
                int tracks = 0;
                foreach(var g in pair.Value)
                {
                    if(tracks++ > 0) json.Append(",");
                    json.Append(ExtractedMaterial.JsonStr(g.Key)).Append(g.Value ? ":true" : ":false");
                }
                json.Append("}");
            }
            json.Append("}");
            json.Append(",\"humanoid\":{");
            int huIdx = 0;
            foreach (var kv in canonicalToTransform)
            {
                if (!boneNames.TryGetValue(kv.Value, out string bn)) continue;
                if (huIdx++ > 0) json.Append(",");
                json.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":").Append(ExtractedMaterial.JsonStr(bn));
            }
            json.Append("}");

            if (morphBytes != null) json.Append(",\"morphs\":\"morphs.bin\"");
            if (iconBytes != null) json.Append(",\"icon\":\"icon.png\"");
            if (!string.IsNullOrEmpty(faceJson)) json.Append(",\"face\":").Append(faceJson);
            if (!string.IsNullOrEmpty(physicsJson)) json.Append(",\"physics\":").Append(physicsJson);
            if (!string.IsNullOrEmpty(contactsJson)) json.Append(",\"contacts\":").Append(contactsJson);

            if (options.ExportShaderSettings && extractedMaterials.Count > 0)
            {
                json.Append(",\"materialSlotsByChunk\":true,\"materials\":{");
                int mi = 0;
                foreach (var kv in extractedMaterials)
                {
                    if (mi++ > 0) json.Append(",");
                    json.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":").Append(kv.Value.ToJson());
                }
                json.Append("}");
            }

            json.Append("}");

            // 12. Always organize into <OutputRoot>/<AvatarName>/<AvatarName>.mcavatar (+ actions/, animator.avcontroller, animator_wheel.json)
            string rawOut = (options.OutputPath ?? "").Trim().Trim('"');
            string safeFolderName = SanitizeFileStem(displayName);
            string outPath;
            if (string.IsNullOrEmpty(rawOut))
            {
                outPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), safeFolderName, safeFolderName + ".mcavatar");
            }
            else if (Directory.Exists(rawOut) || rawOut.EndsWith("\\") || rawOut.EndsWith("/") || !Path.HasExtension(rawOut))
            {
                // Avoid double-nesting if the user already pointed inside <AvatarName>/
                string trimmed = rawOut.TrimEnd('\\', '/');
                string leaf = Path.GetFileName(trimmed);
                if (string.Equals(leaf, safeFolderName, StringComparison.OrdinalIgnoreCase))
                    outPath = Path.Combine(trimmed, safeFolderName + ".mcavatar");
                else
                    outPath = Path.Combine(trimmed, safeFolderName, safeFolderName + ".mcavatar");
            }
            else
            {
                string fileOut = rawOut.EndsWith(".mcavatar", StringComparison.OrdinalIgnoreCase) ? rawOut : (rawOut + ".mcavatar");
                string parentDir = Path.GetDirectoryName(fileOut) ?? "";
                string parentLeaf = Path.GetFileName(parentDir.TrimEnd('\\', '/'));
                string fileStem = SanitizeFileStem(Path.GetFileNameWithoutExtension(fileOut));
                // If user pointed directly at custom/KELNE.mcavatar, put it cleanly into custom/KELNE/KELNE.mcavatar
                if (!string.Equals(parentLeaf, fileStem, StringComparison.OrdinalIgnoreCase))
                    outPath = Path.Combine(parentDir, fileStem, fileStem + ".mcavatar");
                else
                    outPath = fileOut;
            }

            string avatarDir = Path.GetDirectoryName(outPath);
            Directory.CreateDirectory(avatarDir);
            if (totalVertices > 4000000 || nzmBytes.Length > 256 * 1024 * 1024 || chunks.Count > 4096 || texBank.Textures.Count > 1024)
                throw new InvalidDataException("Avatar exceeds model limits (4M vertices, 256 MiB, 4096 chunks, 1024 textures)");
            if ((morphBytes?.Length ?? 0) > 192 * 1024 * 1024) throw new InvalidDataException("Morphs exceed 192 MiB");
            string tmpPath = outPath + ".tmp";
            if (File.Exists(tmpPath)) File.Delete(tmpPath);

            using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                WriteZipEntry(zip, "avatar.json", Encoding.UTF8.GetBytes(json.ToString()));
                WriteZipEntry(zip, "model.nzm", nzmBytes);
                if (morphBytes != null) WriteZipEntry(zip, "morphs.bin", morphBytes);
                if (iconBytes != null) WriteZipEntry(zip, "icon.png", iconBytes);
                if (animExport != null && !string.IsNullOrEmpty(animExport.WheelLayoutJson))
                {
                    WriteZipEntry(zip, "wheel_layout.json", Encoding.UTF8.GetBytes(animExport.WheelLayoutJson));
                    if (!string.IsNullOrEmpty(animExport.WheelControlsJson))
                        WriteZipEntry(zip, "wheel_controls.json", Encoding.UTF8.GetBytes(animExport.WheelControlsJson));
                    foreach (var kv in animExport.WheelIcons)
                        WriteZipEntry(zip, "wheel_icons/" + kv.Key, kv.Value);
                }
                foreach (var kv in texBank.Textures)
                    WriteZipEntry(zip, "textures/" + kv.Key, kv.Value);
                foreach (var kv in shaderBank.Files)
                    WriteZipEntry(zip, "shaders/" + kv.Key, Encoding.UTF8.GetBytes(kv.Value));
                if (shaderBank.ParityEntries.Count > 0)
                    WriteZipEntry(zip, "shader_parity.json", Encoding.UTF8.GetBytes(shaderBank.BuildParityJson()));
                WriteZipEntry(zip, "README.txt", Encoding.UTF8.GetBytes(
                    "Place this avatar folder into .minecraft/config/AnyModel/custom/, then press G (VR: double-click right stick) -> Avatars.\n"));
            }

            if (File.Exists(outPath)) File.Delete(outPath);
            File.Move(tmpPath, outPath);

            // Write animator.avcontroller + actions/*.avanim beside the .mcavatar (inside its storage folder)
            if (animExport != null && !string.IsNullOrEmpty(animExport.ControllerJson))
            {
                string storageDir = avatarDir;
                if (string.Equals(Path.GetFileName(avatarDir), "custom", StringComparison.OrdinalIgnoreCase))
                {
                    storageDir = Path.Combine(avatarDir, Path.GetFileNameWithoutExtension(outPath));
                    Directory.CreateDirectory(storageDir);
                }
                File.WriteAllText(Path.Combine(storageDir, "animator.avcontroller"), animExport.ControllerJson, new UTF8Encoding(false));
                if (animExport.ActionFiles.Count > 0)
                {
                    string actionsDir = Path.Combine(storageDir, "actions");
                    Directory.CreateDirectory(actionsDir);
                    foreach (var kv in animExport.ActionFiles)
                        File.WriteAllBytes(Path.Combine(actionsDir, kv.Key), kv.Value);
                }
            }

            int customShCount = 0;
            int avgParity = 100;
            if (shaderBank.ParityEntries.Count > 0)
            {
                int sum = 0;
                foreach (var pe in shaderBank.ParityEntries)
                {
                    if (pe.Mode == "custom_glsl") customShCount++;
                    sum += pe.ParityPercent;
                }
                avgParity = Mathf.RoundToInt((float)sum / shaderBank.ParityEntries.Count);
                Debug.Log($"[AnyModel] Shader Parity Audit: avg={avgParity}% | materials={shaderBank.ParityEntries.Count} | customGLSL={customShCount} | shaderFiles={shaderBank.Files.Count}");
            }

            return new AnyModelExportResult
            {
                OutputPath = outPath,
                BoneCount = bones.Count,
                ChunkCount = chunks.Count,
                TriangleCount = totalVertices / 3,
                TextureCount = texBank.Textures.Count,
                MorphCount = morphTargets.Count,
                PhysBoneCount = physBones.Count,
                ColliderCount = physColliders.Count,
                AnimatorLayers = animExport != null ? animExport.LayerCount : 0,
                AnimatorActions = animExport != null ? animExport.ActionFiles.Count : 0,
                WheelItems = animExport != null ? animExport.WheelItemCount : 0,
                CustomShaderCount = customShCount,
                ShaderParityPercent = avgParity
            };
        }

        private static string BuildFaceJson(
            AnyModelVrcExtractor.FaceInfo face,
            Dictionary<Transform, string> boneNames,
            Dictionary<(string mesh, string key), string> morphIdMap)
        {
            var sb = new StringBuilder(512);
            sb.Append("{\"version\":1,\"head\":\"Head\",\"eyes\":[");
            int eyeCount = 0;
            if (face.LeftEye != null && boneNames.TryGetValue(face.LeftEye, out string lBone))
            {
                sb.Append("{\"side\":\"left\",\"bone\":").Append(ExtractedMaterial.JsonStr(lBone)).Append(",\"neutral\":[1,0,0,0]}");
                eyeCount++;
            }
            if (face.RightEye != null && boneNames.TryGetValue(face.RightEye, out string rBone))
            {
                if (eyeCount > 0) sb.Append(",");
                sb.Append("{\"side\":\"right\",\"bone\":").Append(ExtractedMaterial.JsonStr(rBone)).Append(",\"neutral\":[1,0,0,0]}");
            }
            sb.Append("],\"limits\":{\"yaw\":")
              .Append(face.YawLimit.ToString("0.##", CultureInfo.InvariantCulture))
              .Append(",\"up\":")
              .Append(face.UpLimit.ToString("0.##", CultureInfo.InvariantCulture))
              .Append(",\"down\":")
              .Append(face.DownLimit.ToString("0.##", CultureInfo.InvariantCulture))
              .Append("},\"autoLook\":")
              .Append(face.AutoLook ? "true" : "false")
              .Append(",\"autoBlink\":")
              .Append(face.AutoBlink ? "true" : "false");

            if (face.VisemeMesh != null && face.VisemeShapes != null)
            {
                string[] roles = { "sil","pp","ff","th","dd","kk","ch","ss","nn","rr","aa","e","ih","oh","ou" };
                var refs = new StringBuilder();
                string mesh = AnyModelAnimatorExtractor.RendererNames.TryGetValue(face.VisemeMesh, out string regVis)
                    ? regVis
                    : SanitizeName(face.VisemeMesh.name, "Mesh");
                for(int i=0;i<Math.Min(roles.Length,face.VisemeShapes.Length);i++)
                    AppendMorphRef(refs,roles[i],mesh,face.VisemeShapes[i],morphIdMap);
                if(refs.Length>0)sb.Append(",\"visemes\":{").Append(refs.ToString(1,refs.Length-1)).Append("}");
            }
            if (face.EyelidMesh != null)
            {
                string mName = AnyModelAnimatorExtractor.RendererNames.TryGetValue(face.EyelidMesh, out string regEye)
                    ? regEye
                    : SanitizeName(face.EyelidMesh.name, "Mesh");
                AppendMorphRef(sb, "blink", mName, face.BlinkShape, morphIdMap);
                AppendMorphRef(sb, "blinkLeft", mName, face.BlinkLeftShape, morphIdMap);
                AppendMorphRef(sb, "blinkRight", mName, face.BlinkRightShape, morphIdMap);
            }
            sb.Append("}");
            return sb.ToString();
        }

        private static void AppendMorphRef(StringBuilder sb, string field, string meshName, string keyName, Dictionary<(string, string), string> map)
        {
            if (string.IsNullOrEmpty(keyName)) return;
            if (!map.TryGetValue((meshName, keyName), out string id)) return;
            sb.Append(",\"").Append(field).Append("\":{\"id\":").Append(ExtractedMaterial.JsonStr(id))
              .Append(",\"mesh\":").Append(ExtractedMaterial.JsonStr(meshName))
              .Append(",\"key\":").Append(ExtractedMaterial.JsonStr(keyName)).Append("}");
        }

        private static byte[] RenderHeadPortrait(Transform head, Vector3 backDir, Vector3 upDir)
        {
            const int size = 256;
            var camObj = new GameObject("_AnyModelIconCam");
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var prev = RenderTexture.active;
            try
            {
                var cam = camObj.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.fieldOfView = 26f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 5f;
                cam.targetTexture = rt;

                Vector3 faceCenter = head.position + upDir * 0.08f;
                Vector3 frontDir = -backDir.normalized;
                camObj.transform.position = faceCenter + frontDir * 0.72f;
                camObj.transform.LookAt(faceCenter, upDir);

                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                return tex.EncodeToPNG();
            }
            catch
            {
                return null;
            }
            finally
            {
                RenderTexture.active = prev;
                UnityEngine.Object.DestroyImmediate(camObj);
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static void AddSubtree(Transform root, HashSet<Transform> set, int maxDepth, HashSet<Transform> ignored = null)
        {
            if (root == null || maxDepth <= 0 || (ignored != null && ignored.Contains(root))) return;
            set.Add(root);
            for (int i = 0; i < root.childCount; i++)
                AddSubtree(root.GetChild(i), set, maxDepth - 1, ignored);
        }

        private static void QuantizeWeights(BoneWeight bw, Transform[] smrBones, Dictionary<Transform, int> boneIndex, int fallbackBone, ushort[] outIds, byte[] outW, int offset)
        {
            int[] idx = { bw.boneIndex0, bw.boneIndex1, bw.boneIndex2, bw.boneIndex3 };
            float[] w = { bw.weight0, bw.weight1, bw.weight2, bw.weight3 };
            var merged = new Dictionary<int, float>(4);
            float sum = 0f;
            for (int k = 0; k < 4; k++)
            {
                if (w[k] <= 0f) continue;
                int mapped = fallbackBone;
                if (idx[k] >= 0 && idx[k] < smrBones.Length && smrBones[idx[k]] != null && boneIndex.TryGetValue(smrBones[idx[k]], out int found))
                    mapped = found;
                merged[mapped] = merged.TryGetValue(mapped, out float cur) ? cur + w[k] : w[k];
                sum += w[k];
            }
            if (sum <= 1e-6f)
            {
                outIds[offset] = (ushort)fallbackBone;
                outW[offset] = 255;
                return;
            }

            var pairs = new List<(int id, float weight)>(merged.Count);
            foreach (var kv in merged) pairs.Add((kv.Key, kv.Value / sum));
            pairs.Sort((a, b) => b.weight.CompareTo(a.weight));

            int count = Mathf.Min(4, pairs.Count);
            int qSum = 0;
            for (int k = 0; k < count; k++)
            {
                outIds[offset + k] = (ushort)pairs[k].id;
                int q = Mathf.Clamp(Mathf.RoundToInt(pairs[k].weight * 255f), 0, 255);
                outW[offset + k] = (byte)q;
                qSum += q;
            }
            int diff = 255 - qSum;
            outW[offset] = (byte)Mathf.Clamp(outW[offset] + diff, 0, 255);
        }

        private static bool normsExists(Mesh m) => m.normals != null && m.normals.Length == m.vertexCount;
        private static Matrix4x4 ZeroMat() => new Matrix4x4();
        private static void AccumMat(ref Matrix4x4 dst, Matrix4x4 src, float w)
        {
            if (w <= 0f) return;
            dst.m00 += src.m00 * w; dst.m01 += src.m01 * w; dst.m02 += src.m02 * w; dst.m03 += src.m03 * w;
            dst.m10 += src.m10 * w; dst.m11 += src.m11 * w; dst.m12 += src.m12 * w; dst.m13 += src.m13 * w;
            dst.m20 += src.m20 * w; dst.m21 += src.m21 * w; dst.m22 += src.m22 * w; dst.m23 += src.m23 * w;
            dst.m30 += src.m30 * w; dst.m31 += src.m31 * w; dst.m32 += src.m32 * w; dst.m33 += src.m33 * w;
        }

        private static void WriteMat3x4(BinaryWriter bw, Matrix4x4 m)
        {
            bw.Write(m.m00); bw.Write(m.m01); bw.Write(m.m02); bw.Write(m.m03);
            bw.Write(m.m10); bw.Write(m.m11); bw.Write(m.m12); bw.Write(m.m13);
            bw.Write(m.m20); bw.Write(m.m21); bw.Write(m.m22); bw.Write(m.m23);
        }

/* AnyModel (c) 2026 devdipe — All Rights Reserved. Public viewing & official use only.
 * AI/LLM-assisted editing, refactoring, or rewriting without written permission is prohibited.
 */
        private static void WriteShortString(BinaryWriter bw, string s)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(s ?? "");
            bw.Write((ushort)bytes.Length);
            bw.Write(bytes);
        }

        private static void WriteIntString(BinaryWriter bw, string s)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(s ?? "");
            bw.Write(bytes.Length);
            bw.Write(bytes);
        }

        private static void WriteZipEntry(ZipArchive zip, string path, byte[] data)
        {
            var level = (path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                         || path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                         || path.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                         || path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
                ? System.IO.Compression.CompressionLevel.NoCompression
                : System.IO.Compression.CompressionLevel.Fastest;
            var entry = zip.CreateEntry(path, level);
            using (var s = entry.Open()) s.Write(data, 0, data.Length);
        }

        private static string MorphTargetId(string mesh, string key)
        {
            using (var sha = SHA1.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(mesh + "\0" + key));
                var sb = new StringBuilder("m_", 14);
                for (int i = 0; i < 6; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private static string SanitizeFileStem(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Avatar";
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(raw.Length);
            foreach (char c in raw.Trim())
                sb.Append(Array.IndexOf(invalid, c) >= 0 ? '_' : c);
            string s = sb.ToString().Trim(' ', '.');
            return string.IsNullOrEmpty(s) ? "Avatar" : (s.Length > 64 ? s.Substring(0, 64) : s);
        }

        private static string SanitizeName(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            string s = raw.Trim();
            if (s.Length > 64) s = s.Substring(0, 64);
            return s;
        }

        private static string MakeSlug(string raw)
        {
            var sb = new StringBuilder(raw.Length);
            foreach (char c in raw.ToLowerInvariant())
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
                    sb.Append(c);
                else if (c == ' ' || c == '.')
                    sb.Append('_');
            }
            string s = sb.ToString().Trim('_');
            if (string.IsNullOrEmpty(s)) s = "avatar";
            if (s.Length > 40) s = s.Substring(0, 40);
            return s;
        }
    }
}
