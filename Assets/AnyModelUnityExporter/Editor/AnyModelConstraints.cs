/* AnyModel (c) 2026 devdipe — All Rights Reserved. Public viewing & official use only.
 * AI/LLM-assisted editing, refactoring, or rewriting without written permission is prohibited.
 */
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Animations;

// © 2026 devdipe — AnyModel. Viewing and official use only; no AI/LLM modifications without permission.
namespace AnyModel.UnityExporter
{
    // Source references are resolved against the same ordered skeleton as model.nzm.
    // Supports Parent/Position/Rotation/Aim constraints (Unity & VRC), animated weights/IsActive/FreezeToWorld,
    // and external (0,0,0) prefab / Modular Avatar World Fixed Object sources (bone=-2, worldFixed=true).
    internal static class AnyModelConstraints
    {
        [Serializable] internal class Source
        {
            [NonSerialized] public Transform transform;
            public int bone;
            public bool worldFixed;
            public float weight;
            public Vector3 offset;
            public Quaternion rotation = Quaternion.identity;
        }
        [Serializable] internal class Rule
        {
            [NonSerialized] public Transform transform;
            [NonSerialized] public Transform worldUpTransform;
            [NonSerialized] public Component component;
            public string key = "";
            public string type = "parent"; // parent, position, rotation, aim
            public bool active = true;
            public bool freezeToWorld;
            public int target, positionAxes, rotationAxes;
            public float weight;
            public Vector3 offset;
            public Quaternion rotation = Quaternion.identity;
            public Vector3 aimAxis = Vector3.forward;
            public Vector3 upAxis = Vector3.up;
            public int worldUpType = 4; // 0=SceneUp, 1=ObjectUp, 2=ObjectRotationUp, 3=Vector, 4=None
            public Vector3 worldUpVector = Vector3.up;
            public int worldUpBone = -1;
            public List<Source> sources = new List<Source>();
        }
        static object GetMember(object obj, string key)
        {
            if (obj == null) return null;
            var t = obj.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var f = t.GetField(key, flags);
            if (f != null) return f.GetValue(obj);
            var p = t.GetProperty(key, flags);
            return (p != null && p.CanRead) ? p.GetValue(obj, null) : null;
        }
        static T Field<T>(object obj, string key, T fallback = default)
        {
            var v = GetMember(obj, key);
            return v is T t ? t : fallback;
        }
        static int Axes(object obj, string channel)
        {
            int flags = 0;
            for (int i = 0; i < 3; i++) if (Field<bool>(obj, "Affects" + channel + "XYZ"[i], true)) flags |= 1 << i;
            return flags;
        }
        static Quaternion ConvertRotation(Vector3 euler)
        {
            var q = Quaternion.Euler(euler);
            return new Quaternion(-q.x, -q.y, q.z, q.w);
        }
        static Vector3 FlipZ(Vector3 v) => new Vector3(v.x, v.y, -v.z);
        static Source MakeSource(Transform bone, float weight, Vector3 position, Vector3 euler)
        {
            return new Source { transform = bone, weight = weight, offset = position, rotation = ConvertRotation(euler) };
        }
        internal static string RelativePath(Transform root, Transform t)
        {
            if (t == null || root == null || t == root) return "";
            var stack = new Stack<string>();
            for (var cur = t; cur != null && cur != root; cur = cur.parent)
                stack.Push(cur.name);
            return string.Join("/", stack);
        }
        internal static List<Rule> Collect(GameObject root, Action<Transform> include)
        {
            var rules = new List<Rule>();
            var keyCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            bool Inside(Transform t) => t && t != root.transform && t.IsChildOf(root.transform);

            foreach (var c in root.GetComponentsInChildren<Behaviour>(true))
            {
                if (!c) continue;
                var rule = new Rule { transform = c.transform, component = c };
                bool isVrc = c.GetType().Namespace == "VRC.SDK3.Dynamics.Constraint.Components";
                if (c is IConstraint native)
                {
                    rule.active = c.enabled && native.constraintActive;
                    rule.weight = Mathf.Clamp01(native.weight);
                    if (c is ParentConstraint parent)
                    {
                        rule.type = "parent";
                        rule.positionAxes = (int)parent.translationAxis;
                        rule.rotationAxes = (int)parent.rotationAxis;
                    }
                    else if (c is PositionConstraint pos)
                    {
                        rule.type = "position";
                        rule.positionAxes = (int)pos.translationAxis;
                        rule.offset = pos.translationOffset;
                    }
                    else if (c is RotationConstraint rot)
                    {
                        rule.type = "rotation";
                        rule.rotationAxes = (int)rot.rotationAxis;
                        rule.rotation = ConvertRotation(rot.rotationOffset);
                    }
                    else if (c is AimConstraint aim)
                    {
                        rule.type = "aim";
                        rule.rotationAxes = (int)aim.rotationAxis;
                        rule.rotation = ConvertRotation(aim.rotationOffset);
                        rule.aimAxis = aim.aimVector;
                        rule.upAxis = aim.upVector;
                        rule.worldUpType = (int)aim.worldUpType;
                        rule.worldUpVector = aim.worldUpVector;
                        rule.worldUpTransform = aim.worldUpObject;
                    }
                    else { Debug.LogWarning("AnyModel unsupported constraint: " + c); continue; }
                    for (int i = 0; i < native.sourceCount; i++)
                    {
                        var s = native.GetSource(i);
                        var pc = c as ParentConstraint;
                        rule.sources.Add(MakeSource(s.sourceTransform, Mathf.Clamp01(s.weight),
                            pc ? pc.GetTranslationOffset(i) : Vector3.zero,
                            pc ? pc.GetRotationOffset(i) : Vector3.zero));
                    }
                }
                else if (isVrc)
                {
                    string kind = c.GetType().Name;
                    if (kind != "VRCParentConstraint" && kind != "VRCPositionConstraint"
                        && kind != "VRCRotationConstraint" && kind != "VRCAimConstraint")
                    {
                        Debug.LogWarning("AnyModel unsupported constraint mode: " + c);
                        continue;
                    }
                    if (Field<bool>(c, "SolveInLocalSpace", false))
                    {
                        Debug.LogWarning("AnyModel skipping SolveInLocalSpace constraint: " + c);
                        continue;
                    }
                    rule.active = c.enabled && Field<bool>(c, "IsActive", true);
                    rule.freezeToWorld = Field<bool>(c, "FreezeToWorld", false);
                    rule.weight = Mathf.Clamp01(Field<float>(c, "GlobalWeight", 1f));
                    var target = Field<Transform>(c, "TargetTransform", null);
                    if (target) rule.transform = target;
                    if (kind == "VRCParentConstraint")
                    {
                        rule.type = "parent";
                        rule.positionAxes = Axes(c, "Position");
                        rule.rotationAxes = Axes(c, "Rotation");
                    }
                    else if (kind == "VRCPositionConstraint")
                    {
                        rule.type = "position";
                        rule.positionAxes = Axes(c, "Position");
                        rule.offset = Field<Vector3>(c, "PositionOffset", Vector3.zero);
                    }
                    else if (kind == "VRCRotationConstraint")
                    {
                        rule.type = "rotation";
                        rule.rotationAxes = Axes(c, "Rotation");
                        rule.rotation = ConvertRotation(Field<Vector3>(c, "RotationOffset", Vector3.zero));
                    }
                    else
                    {
                        rule.type = "aim";
                        rule.rotationAxes = Axes(c, "Rotation");
                        rule.rotation = ConvertRotation(Field<Vector3>(c, "RotationOffset", Vector3.zero));
                        rule.aimAxis = Field<Vector3>(c, "AimAxis", Vector3.forward);
                        rule.upAxis = Field<Vector3>(c, "UpAxis", Vector3.up);
                        object wupObj = GetMember(c, "WorldUp");
                        rule.worldUpType = wupObj != null ? Convert.ToInt32(wupObj) : 4;
                        rule.worldUpVector = Field<Vector3>(c, "WorldUpVector", Vector3.up);
                        rule.worldUpTransform = Field<Transform>(c, "WorldUpTransform", null);
                    }
                    if (GetMember(c, "Sources") is IEnumerable srcs)
                    {
                        foreach (var s in srcs)
                        {
                            if (s == null) continue;
                            rule.sources.Add(MakeSource(
                                Field<Transform>(s, "SourceTransform", null),
                                Mathf.Clamp01(Field<float>(s, "Weight", 0f)),
                                kind == "VRCParentConstraint" ? Field<Vector3>(s, "ParentPositionOffset", Vector3.zero) : Vector3.zero,
                                kind == "VRCParentConstraint" ? Field<Vector3>(s, "ParentRotationOffset", Vector3.zero) : Vector3.zero));
                        }
                    }
                }
                else continue;

// Copyright © 2026 devdipe (AnyModel). All Rights Reserved — viewing and official use only.
// Unauthorized modification, redistribution, or forks are prohibited.
// AI/LLM-assisted editing, refactoring, or rewriting requires the author's written permission.
                if (!Inside(rule.transform)) continue;
                // Keep external (0,0,0) prefab / MA World Fixed Object / scene-root world anchors as worldFixed sources!
                for (int i = 0; i < rule.sources.Count; i++)
                {
                    var s = rule.sources[i];
                    if (s.transform == null) continue;
                    if (!Inside(s.transform))
                    {
                        s.worldFixed = true;
                        s.bone = -2;
                    }
                }
                rule.sources.RemoveAll(s => s.transform == null);
                if (rule.sources.Count == 0 && !rule.freezeToWorld) continue;

                string baseKey = RelativePath(root.transform, c.transform);
                if (string.IsNullOrEmpty(baseKey)) baseKey = c.transform.name;
                string keyWithType = baseKey + "|" + c.GetType().Name;
                if (keyCounts.TryGetValue(keyWithType, out int cnt))
                {
                    keyCounts[keyWithType] = cnt + 1;
                    rule.key = keyWithType + "#" + cnt;
                }
                else
                {
                    keyCounts[keyWithType] = 1;
                    rule.key = keyWithType;
                }

// Notice: proprietary AnyModel code (devdipe, 2026). Do not fork, redistribute, or rewrite via AI/LLM tools.
                include(rule.transform);
                if (Inside(rule.worldUpTransform)) include(rule.worldUpTransform);
                foreach (var s in rule.sources)
                    if (!s.worldFixed && Inside(s.transform)) include(s.transform);
                rules.Add(rule);
            }
            return rules;
        }
        internal static string Encode(List<Rule> rules, Dictionary<Transform, int> ids, float factor, Matrix4x4 basis)
        {
            var entries = new List<string>();
            foreach (var r in rules)
            {
                if (!ids.TryGetValue(r.transform, out int targetId)) continue;
                r.target = targetId;
                r.offset = basis.MultiplyVector(r.offset) * factor;
                r.aimAxis = FlipZ(r.aimAxis);
                r.upAxis = FlipZ(r.upAxis);
                r.worldUpVector = (r.worldUpType == 2) ? FlipZ(r.worldUpVector) : basis.MultiplyVector(r.worldUpVector);
                r.worldUpBone = (r.worldUpTransform != null && ids.TryGetValue(r.worldUpTransform, out int wub)) ? wub : -1;
                foreach (var s in r.sources)
                {
                    if (s.worldFixed)
                    {
                        s.bone = -2;
                        s.offset = basis.MultiplyVector(s.offset) * factor;
                    }
                    else
                    {
                        s.bone = ids.TryGetValue(s.transform, out int sid) ? sid : -1;
                        s.offset = Vector3.Scale(s.offset, s.transform.lossyScale) * factor;
                        s.offset.z = -s.offset.z;
                    }
                }
                r.sources.RemoveAll(s => s.bone == -1);
                entries.Add(JsonUtility.ToJson(r));
            }
            return "[" + string.Join(",", entries) + "]";
        }
    }
}
