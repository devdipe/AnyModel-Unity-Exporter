// Notice: proprietary AnyModel code (devdipe, 2026). Do not fork, redistribute, or rewrite via AI/LLM tools.
// Do not modify, redistribute, or edit this code with AI/LLM tools without author permission.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace AnyModel.UnityExporter
{
    /// <summary>
    /// Exports VRChat SDK 3.0 FX AnimatorController, VRCExpressionParameters, and VRCExpressionsMenu
    /// into AnyModel's animator.avcontroller, actions/*.avanim, wheel_layout.json, and wheel_icons/*.png.
    /// Uses reflection for VRC SDK types so it compiles in any Unity project.
    /// </summary>
    internal static class AnyModelAnimatorExtractor
    {
        internal static readonly Dictionary<Renderer,string> RendererNames = new Dictionary<Renderer,string>();
        private static readonly HashSet<string> ActiveConstraintKeys = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> ConstraintKeyByPathAndType = new Dictionary<string, string>(StringComparer.Ordinal);
        internal static string UniqueRenderer(Renderer renderer, string basis, Dictionary<string,bool> used)
        {
            string result = basis;
            for(int i=2; used.ContainsKey(result); i++){
                string suffix = "__" + i;
                result = basis.Substring(0,Math.Min(64-suffix.Length,basis.Length)) + suffix;
            }
            RendererNames[renderer] = result;
            return result;
        }
        internal static readonly Dictionary<string,Dictionary<string,bool>> VisibilityGates = new Dictionary<string,Dictionary<string,bool>>();
        // Keep activeSelf at each ancestor separate from Renderer.enabled.
        private static string Gate(Renderer r, Transform target, string mesh, bool enabledTrack)
        {
            if (!VisibilityGates.TryGetValue(mesh, out var defaults))
                VisibilityGates[mesh] = defaults = new Dictionary<string,bool>();
            string key = "@gate:r:" + mesh;
            defaults[key] = r.enabled;
            int depth = 0;
            for (var node = r.transform; node != null && node.parent != null; node = node.parent, depth++)
            {
                string id = "@gate:" + depth + ":" + mesh;
                defaults[id] = node.gameObject.activeSelf;
                if (!enabledTrack && node == target) key = id;
            }
            return key;
        }

        private static readonly HashSet<string> HumanoidMuscleNames = new HashSet<string>(HumanTrait.MuscleName, StringComparer.Ordinal);
        private static readonly HashSet<string> FingerMuscleNames = BuildFingerMuscleNames();

        private static HashSet<string> BuildFingerMuscleNames()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            var muscleNames = HumanTrait.MuscleName;
            var boneNames = HumanTrait.BoneName;
            for (int m = 0; m < muscleNames.Length; m++)
            {
                int b = HumanTrait.BoneFromMuscle(m);
                if (b >= 0 && b < boneNames.Length
                    && Enum.TryParse<HumanBodyBones>(boneNames[b].Replace(" ", ""), out var role)
                    && (int)role >= (int)HumanBodyBones.LeftThumbProximal
                    && (int)role <= (int)HumanBodyBones.RightLittleDistal)
                {
                    set.Add(muscleNames[m]);
                }
            }
            return set;
        }

        private static bool IsHumanoidMuscleProp(string prop, out bool isFingerOnly)
        {
            isFingerOnly = false;
            if (string.IsNullOrEmpty(prop)) return false;
            if (prop.StartsWith("LeftHand.", StringComparison.Ordinal) || prop.StartsWith("RightHand.", StringComparison.Ordinal))
            {
                isFingerOnly = true;
                return true;
            }
            if (prop.StartsWith("RootT.", StringComparison.Ordinal) || prop.StartsWith("RootQ.", StringComparison.Ordinal)
                || prop.StartsWith("MotionT.", StringComparison.Ordinal) || prop.StartsWith("MotionQ.", StringComparison.Ordinal))
            {
                return true;
            }
            if (HumanoidMuscleNames.Contains(prop))
            {
                isFingerOnly = FingerMuscleNames.Contains(prop);
                return true;
            }
            return false;
        }

        internal sealed class AnimatorExportResult
        {
            public string ControllerJson;
            public string WheelLayoutJson;
            public string WheelControlsJson;
            public readonly Dictionary<string, byte[]> ActionFiles = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            public readonly Dictionary<string, byte[]> WheelIcons = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            public int LayerCount;
            public int ParameterCount;
            public int WheelItemCount;
        }

        private sealed class ParamInfo
        {
            public string SafeName;
            public string Type; // BOOL, INT, FLOAT, TRIGGER
            public float DefaultValue;
            public float Min = 0f;
            public float Max = 1f;
            public bool Saved;
            public bool Wheel;
        }

        public static AnimatorExportResult Extract(
            GameObject avatarRoot,
            Animator humanoidAnimator,
            string profileId,
            HashSet<string> exportedMeshNames,
            Dictionary<(string mesh, string key), string> morphIdMap,
            Dictionary<(string mesh, string key), float> bakedMorphWeights,
            List<Transform> bones,
            Dictionary<Transform, string> boneNames,
            int[] parentIndices,
            Matrix4x4[] localRestMats,
            Matrix4x4[] globalRestMats,
            Matrix4x4 basis4,
            Matrix4x4 flipZ,
            Func<Vector3, Vector3> worldPointToEngine,
            Dictionary<(Renderer renderer, int submesh), string> slotKeysByRendererSub = null,
            Func<Material, string> registerSwapMaterial = null,
            List<AnyModelConstraints.Rule> constraints = null)
        {
            ActiveConstraintKeys.Clear();
            ConstraintKeyByPathAndType.Clear();
            if (constraints != null)
            {
                foreach (var r in constraints)
                {
                    if (r == null || string.IsNullOrEmpty(r.key)) continue;
                    ActiveConstraintKeys.Add(r.key);
                    string p = r.key;
                    int hash = p.LastIndexOf('#');
                    if (hash > 0) p = p.Substring(0, hash);
                    if (!ConstraintKeyByPathAndType.ContainsKey(p)) ConstraintKeyByPathAndType[p] = r.key;
                }
            }
            var result = new AnimatorExportResult();
            Component desc = AnyModelVrcExtractor.FindDescriptor(avatarRoot);
            if (humanoidAnimator == null)
                humanoidAnimator = Array.Find(avatarRoot.GetComponentsInChildren<Animator>(true), a => a != null && a.isHuman);

            var controllers = FindVrcControllers(desc, humanoidAnimator, out var playableRoles, out var perControllerOverrides);
            if (controllers.Count == 0) return result;

            // 1. Collect parameters from VRCExpressionParameters + FX AnimatorController
            var paramMap = new Dictionary<string, ParamInfo>(StringComparer.Ordinal);
            var usedParamNames = new HashSet<string>(StringComparer.Ordinal);

            string RegisterParam(string rawName, string type, float defVal, bool saved)
            {
                if (string.IsNullOrWhiteSpace(rawName)) return null;
                if (paramMap.TryGetValue(rawName, out var existing))
                {
                    if (saved) existing.Saved = true;
                    return existing.SafeName;
                }
                if (paramMap.Count >= 2035) throw new InvalidDataException("Too many Animator parameters");
                string safe = SanitizeParamName(rawName);
                if (safe.StartsWith("game.", StringComparison.OrdinalIgnoreCase)) safe = "vrc_" + safe;
                string unique = safe;
                int n = 1;
                while (!usedParamNames.Add(unique)) unique = $"{safe}_{n++}";
                if (unique.Length > 63) unique = unique.Substring(0, 63);

                var info = new ParamInfo
                {
                    SafeName = unique,
                    Type = type,
                    DefaultValue = defVal,
                    Min = type == "INT" ? 0f : 0f,
                    Max = type == "INT" ? 255f : 1f,
                    Saved = saved,
                    Wheel = false
                };
                paramMap[rawName] = info;
                return unique;
            }

            // VRCExpressionParameters
            object exprParams = GetMember(desc, "expressionParameters");
            if (exprParams != null && GetMember(exprParams, "parameters") is IEnumerable pEnum)
            {
                foreach (object p in pEnum)
                {
                    if (p == null) continue;
                    string pName = GetMember(p, "name") as string;
                    if (string.IsNullOrWhiteSpace(pName)) continue;
                    string vt = (GetMember(p, "valueType")?.ToString() ?? "Bool").ToLowerInvariant();
                    string t = vt.Contains("int") ? "INT" : vt.Contains("float") ? "FLOAT" : "BOOL";
                    float dv = GetFloatMember(p, "defaultValue", 0f);
                    bool saved = GetBoolMember(p, "saved", true);
                    RegisterParam(pName, t, dv, saved);
                }
            }

            // All VRC AnimatorController parameters (FX + Gesture + Action)
            foreach (var ctrl in controllers)
            foreach (var p in ctrl.parameters)
            {
                string t = p.type == AnimatorControllerParameterType.Int ? "INT"
                         : p.type == AnimatorControllerParameterType.Float ? "FLOAT"
                         : p.type == AnimatorControllerParameterType.Trigger ? "TRIGGER"
                         : "BOOL";
                float dv = p.type == AnimatorControllerParameterType.Int ? p.defaultInt
                         : p.type == AnimatorControllerParameterType.Float ? p.defaultFloat
                         : p.defaultBool ? 1f : 0f;
                RegisterParam(p.name, t, dv, false);
                if (t == "FLOAT" && paramMap.TryGetValue(p.name, out var range))
                {
                    range.Min = Mathf.Min(range.Min, dv);
                    range.Max = Mathf.Max(range.Max, dv);
                    switch (p.name)
                    {
                        case "VelocityX": case "VelocityY": case "VelocityZ": case "AngularY":
                            range.Min = -1000; range.Max = 1000; break;
                        case "VelocityMagnitude": range.Max = 1000; break;
                    }
                }
            }

            // 2. Walk VRCExpressionsMenu (BFS so all root submenus like Motion + Clothes are always included!)
            var wheelItems = new List<string>();
            var wheelControls = new List<string>();
            object rootMenu = GetMember(desc, "expressionsMenu");
            if (rootMenu != null)
            {
                WalkVrcMenuBfs(rootMenu, paramMap, wheelItems, wheelControls, result.WheelIcons);
            }
            if (wheelItems.Count > 0)
            {
                result.WheelLayoutJson = "[" + string.Join(",", wheelItems) + "]";
                result.WheelItemCount = wheelItems.Count;
            }
            if (wheelControls.Count > 0)
            {
                result.WheelControlsJson = "[" + string.Join(",", wheelControls) + "]";
            }

            // 3. Export unique AnimationClips used by FX layers into actions/*.avanim
            var bindingsByHash = new BindingIndex(avatarRoot, morphIdMap);
            bindingsByHash.ReadOverrides(controllers);
            var clipIdMap = new Dictionary<AnimationClip, (string id, bool bones)>();
            var exportedClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var layersJson = new List<string>();

            // Layer 0: Always include AnyModel's default Movement layer so walk/run/idle/jump work!
            layersJson.Add(BuildDefaultMovementLayerJson());

            const int fxLayerCap = 511;
            for(int controllerIndex=0;controllerIndex<controllers.Count;controllerIndex++)
            {
            var ctrl=controllers[controllerIndex];
            var ctrlOverrides = perControllerOverrides[controllerIndex];
            var controllerLayers = ctrl.layers;
            for (int layerIndex = 0; layerIndex < controllerLayers.Length; layerIndex++)
            {
                var layer = controllerLayers[layerIndex];
                if (layersJson.Count >= fxLayerCap + 1) throw new InvalidDataException("Animator exceeds 512 layers");
                bool additive = layer.blendingMode == AnimatorLayerBlendingMode.Additive;
                var sm = layer.stateMachine;
                if (sm == null) continue;

                // Collect all states recursively across top-level + nested Sub-StateMachines (e.g. VRChat Action -> Standing / Seated / AFK)
                var allStates = new List<ChildAnimatorState>();
                var allStateMachines = new List<AnimatorStateMachine>();
                CollectStateMachinesRecursive(sm, allStates, allStateMachines);
                if (allStates.Count == 0) continue;

                // Map state -> owning state machine and stateMachine -> parent state machine so Sub-StateMachine behaviours apply too
                var parents = new Dictionary<AnimatorStateMachine, AnimatorStateMachine>();
                var owners = new Dictionary<AnimatorState, AnimatorStateMachine>();
                foreach (var machine in allStateMachines)
                {
                    foreach (var child in machine.stateMachines)
                        if (child.stateMachine != null) parents[child.stateMachine] = machine;
                    foreach (var child in machine.states)
                        if (child.state != null) owners[child.state] = machine;
                }

                List<StateMachineBehaviour> CollectStateBehaviours(AnimatorState state)
                {
                    var list = new List<StateMachineBehaviour>();
                    if (state.behaviours != null) list.AddRange(state.behaviours);
                    if (owners.TryGetValue(state, out var ownerSm))
                    {
                        var cur = ownerSm;
                        while (cur != null)
                        {
                            if (cur.behaviours != null && cur.behaviours.Length > 0) list.AddRange(cur.behaviours);
                            parents.TryGetValue(cur, out cur);
                        }
                    }
                    return list;
                }

                var stateIdMap = new Dictionary<AnimatorState, string>();
                var statesJson = new List<string>();
                int stateSeq = 0;
                bool layerHasBones = false;

                foreach (var cs in allStates)
                {
                    if (cs.state == null) continue;
                    if (stateIdMap.ContainsKey(cs.state)) continue;
                    string sId = MakeSafeId($"s_{stateSeq++}_{cs.state.name}", 60);
                    stateIdMap[cs.state] = sId;

                    string motionJson = "{\"kind\":\"EMPTY\",\"clip\":\"\",\"parameter\":\"\",\"parameterY\":\"\",\"children\":[]}";
                    bool isLooping = false;
                    if (cs.state.motion != null)
                    {
                        motionJson = BuildMotionJson(cs.state.motion, 0, paramMap, bindingsByHash, ctrlOverrides, clipIdMap,
                            profileId, avatarRoot, humanoidAnimator, exportedMeshNames, morphIdMap, bakedMorphWeights,
                            bones, boneNames, parentIndices, localRestMats, globalRestMats, basis4, flipZ, worldPointToEngine,
                            result.ActionFiles, exportedClips, slotKeysByRendererSub, registerSwapMaterial, ref layerHasBones, ref isLooping);
                    }

                    // Extract VRCAvatarParameterDriver behaviours on this state (and enclosing sub-state machines) -> state.enter
                    var allBehaviours = CollectStateBehaviours(cs.state);
                    string enterJson = ExtractParameterDriverJson(allBehaviours, paramMap, out var drivers);

                    float speed = Mathf.Clamp(cs.state.speed, 0f, 64f);
                    string speedParam = cs.state.speedParameterActive &&
                        paramMap.TryGetValue(cs.state.speedParameter ?? "", out var speedInfo) ? speedInfo.SafeName : "";
                    var sbState = new StringBuilder(256);
                    sbState.Append("{");
                    sbState.Append("\"id\":").Append(ExtractedMaterial.JsonStr(sId));
                    sbState.Append(",\"name\":").Append(ExtractedMaterial.JsonStr(SafeLabel(cs.state.name, "State")));
                    string timeParam = cs.state.timeParameterActive &&
                        paramMap.TryGetValue(cs.state.timeParameter ?? "", out var timeInfo) ? timeInfo.SafeName : "";
                    sbState.Append(",\"timeParameter\":").Append(ExtractedMaterial.JsonStr(timeParam));
                    sbState.Append(",\"motion\":").Append(motionJson);
                    sbState.Append(",\"speedParameter\":").Append(ExtractedMaterial.JsonStr(speedParam));
                    sbState.Append(",\"speed\":").Append(Fmt(speed));
                    sbState.Append(",\"loop\":").Append(isLooping ? "true" : "false");
                    sbState.Append(",\"syncPhase\":false");
                    sbState.Append(",\"x\":").Append(Fmt(cs.position.x));
                    sbState.Append(",\"y\":").Append(Fmt(cs.position.y));
                    sbState.Append(",\"enter\":").Append(enterJson);
                    var controls = new List<string>();
                    foreach(var behaviour in allBehaviours)
                    {
                        if (!behaviour) continue;
                        string type=behaviour.GetType().Name;
                        if(type!="VRCAnimatorLayerControl" && type!="VRCPlayableLayerControl")continue;
                        bool whole=type=="VRCPlayableLayerControl";
                        string role=GetMember(behaviour,whole?"layer":"playable")?.ToString();
                        if(string.IsNullOrEmpty(role))continue;
                        int slot=whole ? -1 : Convert.ToInt32(GetMember(behaviour,"layer"));
                        float goal=Mathf.Clamp01(Convert.ToSingle(GetMember(behaviour,"goalWeight")));
                        float duration=Mathf.Clamp(Convert.ToSingle(GetMember(behaviour,"blendDuration")),0,600);
                        controls.Add("{\"role\":"+ExtractedMaterial.JsonStr(role)+",\"slot\":"+slot+
                            ",\"goal\":"+Fmt(goal)+",\"duration\":"+Fmt(duration)+"}");
                    }
                    if(controls.Count!=0)sbState.Append(",\"layerControls\":[").Append(string.Join(",",controls)).Append("]");
                    if (drivers != null) sbState.Append(",\"drivers\":").Append(drivers);
                    sbState.Append("}");
                    statesJson.Add(sbState.ToString());
                }

                if (statesJson.Count == 0) continue;

                string entryId = (sm.defaultState != null && stateIdMap.TryGetValue(sm.defaultState, out string dId))
                    ? dId
                    : stateIdMap[allStates[0].state];

                var transJson = new List<string>();
                int trSeq = 0;

                void EmitTransition(string fromId, string toId, List<string> conds, float duration, float exitTime, bool hasExitTime, AnimatorStateTransition timing = null, bool anyState = false)
                {
                    if (transJson.Count >= 16384) throw new InvalidDataException("Too many transitions in " + layer.name);
                    if (conds == null) return;
                    if (conds.Count == 0 && !hasExitTime && !fromId.StartsWith("route_")) return;
                    string tId = MakeSafeId($"tr_{trSeq++}", 48);
                    transJson.Add(
                        "{" +
                        "\"id\":" + ExtractedMaterial.JsonStr(tId) +
                        ",\"from\":" + ExtractedMaterial.JsonStr(fromId) +
                        ",\"to\":" + ExtractedMaterial.JsonStr(toId) +
                        ",\"conditions\":[" + string.Join(",", conds) + "]" +
                        ",\"duration\":" + Fmt(Mathf.Clamp(duration, 0f, 10f)) +
                        ",\"exitTime\":" + Fmt(Mathf.Clamp(exitTime, 0f, 100f)) +
                        ",\"offset\":" + Fmt(timing == null ? 0f : Mathf.Repeat(timing.offset, 1f)) +
                        ",\"normalizedDuration\":" + (timing != null && !timing.hasFixedDuration ? "true" : "false") +
                        ",\"hasExitTime\":" + (hasExitTime ? "true" : "false") +
                        ",\"interrupt\":" + (timing == null || timing.interruptionSource != TransitionInterruptionSource.None ? "true" : "false") +
                        ",\"self\":" + (anyState && timing != null && timing.canTransitionToSelf ? "true" : "false") +
                        "}");
                }

                List<string> BuildConds(AnimatorCondition[] rawConds)
                {
                    var conds = new List<string>();
                    if (rawConds == null) return conds;
                    foreach (var cond in rawConds)
                    {
                        if (string.IsNullOrEmpty(cond.parameter) || !paramMap.TryGetValue(cond.parameter, out var pi))
                        {
                            Debug.LogWarning($"AnyModel: blocked transition on layer {layer.name}, unresolved parameter {cond.parameter}");
                            return null;
                        }
                        string op;
                        float val = cond.threshold;
                        switch (cond.mode)
                        {
                            case AnimatorConditionMode.If: op = "=="; val = 1f; break;
                            case AnimatorConditionMode.IfNot: op = "=="; val = 0f; break;
                            case AnimatorConditionMode.Greater: op = ">"; break;
                            case AnimatorConditionMode.Less: op = "<"; break;
                            case AnimatorConditionMode.Equals: op = "=="; break;
                            case AnimatorConditionMode.NotEqual: op = "!="; break;
                            default: Debug.LogWarning("AnyModel: unsupported condition " + cond.mode); return null;
                        }
                        if (pi.Type == "INT")
                        {
                            if (val > pi.Max) pi.Max = Mathf.Clamp(val, 1f, 255f);
                            if (val < pi.Min) pi.Min = Mathf.Clamp(val, -255f, 0f);
                        }
                        else if (pi.Type == "FLOAT" && float.IsFinite(val))
                        {
                            if (val > pi.Max) pi.Max = Mathf.Clamp(val, 1f, 1000f);
                            if (val < pi.Min) pi.Min = Mathf.Clamp(val, -1000f, 0f);
                        }
                        conds.Add("{\"parameter\":" + ExtractedMaterial.JsonStr(pi.SafeName) +
                                  ",\"op\":" + ExtractedMaterial.JsonStr(op) +
                                  ",\"value\":" + Fmt(val) + "}");
                    }
                    return conds;
                }

                // Share each nested entry/exit decision across all incoming edges.
                string Route(AnimatorStateMachine machine, bool exit = false) =>
                    "route_" + (exit ? "out_" : "in_") + allStateMachines.IndexOf(machine);
                string Destination(AnimatorTransitionBase edge, AnimatorStateMachine owner)
                {
                    if (edge.isExit) return Route(owner, true);
                    if (edge.destinationStateMachine != null) return Route(edge.destinationStateMachine);
                    return edge.destinationState != null && stateIdMap.TryGetValue(edge.destinationState, out var id) ? id : null;
                }
                void Branch(string source, AnimatorTransitionBase edge, AnimatorStateMachine owner, bool anyState = false)
                {
                    if (edge == null || edge.mute) return;
                    string dest = Destination(edge, owner);
                    if (dest == null) return;
                    var timed = edge as AnimatorStateTransition;
                    EmitTransition(source, dest, BuildConds(edge.conditions), timed?.duration ?? 0,
                        timed?.exitTime ?? 0, timed?.hasExitTime ?? false, timed, anyState);
                }
                foreach (var machine in allStateMachines)
                {
                    string input = Route(machine), output = Route(machine, true);
                    foreach (string route in new[] { input, output })
                        statesJson.Add("{\"id\":\"" + route + "\",\"name\":\"" + route +
                            "\",\"router\":true,\"motion\":{\"kind\":\"EMPTY\"}}");
                    foreach (var edge in machine.entryTransitions) Branch(input, edge, machine);
                    var fallback = machine.defaultState;
                    if (fallback != null && stateIdMap.TryGetValue(fallback, out var defaultId))
                        EmitTransition(input, defaultId, new List<string>(), 0, 0, false);
                    else if (machine.stateMachines.Length > 0)
                        EmitTransition(input, Route(machine.stateMachines[0].stateMachine), new List<string>(), 0, 0, false);
                    if (parents.TryGetValue(machine, out var parent))
                    {
                        foreach (var edge in parent.GetStateMachineTransitions(machine)) Branch(output, edge, parent);
                        EmitTransition(output, Route(parent, true), new List<string>(), 0, 0, false);
                    }
                    else EmitTransition(output, input, new List<string>(), 0, 0, false);
                    foreach (var edge in machine.anyStateTransitions)
                    {
                        if (machine == sm) Branch("ANY", edge, machine, true);
                        else foreach (var pair in owners)
                        {
                            var scope = pair.Value;
                            while (scope != machine && parents.TryGetValue(scope, out var next)) scope = next;
                            if (scope == machine) Branch(stateIdMap[pair.Key], edge, machine, true);
                        }
                    }
                }
                entryId = Route(sm);
                foreach (var pair in owners)
                    foreach (var edge in pair.Key.transitions) Branch(stateIdMap[pair.Key], edge, pair.Value);
                if (statesJson.Count > 4096) throw new InvalidDataException("Too many states in " + layer.name);

                string lId = MakeSafeId($"fx_{layersJson.Count}_{layer.name}", 56);
                string layerMask = layerHasBones ? "ALL" : "NONE";
                float weight = layerIndex == 0 ? 1f : Mathf.Clamp01(layer.defaultWeight);
                var allowed = new List<string>();
                if (layerHasBones && layer.avatarMask != null)
                {
                    var mask = layer.avatarMask;
                    var roles = new Dictionary<Transform, AvatarMaskBodyPart>();
                    var rig = humanoidAnimator;
                    if (rig && rig.isHuman)
                    {
                        for (int k=0;k<(int)HumanBodyBones.LastBone;k++)
                        {
                            var role=(HumanBodyBones)k;
                            var tr=rig.GetBoneTransform(role);
                            if (!tr) continue;
                            AvatarMaskBodyPart part;
                            switch (role)
                            {
                                case HumanBodyBones.Hips: part=AvatarMaskBodyPart.Root; break;
                                case HumanBodyBones.Neck: case HumanBodyBones.Head: case HumanBodyBones.Jaw:
                                case HumanBodyBones.LeftEye: case HumanBodyBones.RightEye: part=AvatarMaskBodyPart.Head; break;
                                case HumanBodyBones.LeftUpperLeg: case HumanBodyBones.LeftLowerLeg: case HumanBodyBones.LeftFoot: case HumanBodyBones.LeftToes: part=AvatarMaskBodyPart.LeftLeg; break;
                                case HumanBodyBones.RightUpperLeg: case HumanBodyBones.RightLowerLeg: case HumanBodyBones.RightFoot: case HumanBodyBones.RightToes: part=AvatarMaskBodyPart.RightLeg; break;
                                case HumanBodyBones.LeftShoulder: case HumanBodyBones.LeftUpperArm: case HumanBodyBones.LeftLowerArm: case HumanBodyBones.LeftHand: part=AvatarMaskBodyPart.LeftArm; break;
                                case HumanBodyBones.RightShoulder: case HumanBodyBones.RightUpperArm: case HumanBodyBones.RightLowerArm: case HumanBodyBones.RightHand: part=AvatarMaskBodyPart.RightArm; break;
                                default:
                                    part=k >= (int)HumanBodyBones.LeftThumbProximal && k <= (int)HumanBodyBones.LeftLittleDistal ? AvatarMaskBodyPart.LeftFingers :
                                         k >= (int)HumanBodyBones.RightThumbProximal && k <= (int)HumanBodyBones.RightLittleDistal ? AvatarMaskBodyPart.RightFingers : AvatarMaskBodyPart.Body;
                                    break;
                            }
                            roles[tr]=part;
                        }
                    }
                    var paths=new Dictionary<string,bool>(StringComparer.Ordinal);
                    for(int k=0;k<mask.transformCount;k++)paths[mask.GetTransformPath(k)]=mask.GetTransformActive(k);
                    foreach(var tr in bones)
                    {
                        bool enabled=roles.TryGetValue(tr,out var part)?mask.GetHumanoidBodyPartActive(part):
                            paths.Count==0 || (paths.TryGetValue(AnimationUtility.CalculateTransformPath(tr,avatarRoot.transform),out var active) && active);
                        if(enabled)allowed.Add(ExtractedMaterial.JsonStr(boneNames[tr]));
                    }
                    layerMask=allowed.Count==bones.Count?"ALL":allowed.Count==0?"NONE":"CUSTOM";
                }
                layersJson.Add(
                    "{" +
                    "\"id\":" + ExtractedMaterial.JsonStr(lId) +
                    ",\"name\":" + ExtractedMaterial.JsonStr(SafeLabel(layer.name, "FX Layer")) +
                    ",\"entry\":" + ExtractedMaterial.JsonStr(entryId) +
                    ",\"playable\":" + ExtractedMaterial.JsonStr(playableRoles[controllerIndex]) +
                    ",\"slot\":" + layerIndex +
                    ",\"mask\":" + ExtractedMaterial.JsonStr(layerMask) +
                    ",\"weight\":" + Fmt(weight) +
                    ",\"firstPersonWeight\":0.2" +
                    ",\"additive\":" + (additive ? "true" : "false") + ",\"morphs\":true,\"objects\":true,\"overrideVr\":" + (layerHasBones ? "true" : "false") +
                    ",\"bones\":[" + (layerMask == "CUSTOM" ? string.Join(",", allowed) : "") + "]" +
                    ",\"states\":[" + string.Join(",", statesJson) + "]" +
                    ",\"transitions\":[" + string.Join(",", transJson) + "]" +
                    "}");
            }

            }
            // 4. Assemble AnimatorGraph JSON (built-in game.* parameters + VRC parameters)
            var paramsJson = new List<string>();
            AddGameParameters(paramsJson);
            foreach (var pi in paramMap.Values)
            {
                paramsJson.Add(
                    "{" +
                    "\"name\":" + ExtractedMaterial.JsonStr(pi.SafeName) +
                    ",\"type\":" + ExtractedMaterial.JsonStr(pi.Type) +
                    ",\"value\":" + Fmt(pi.DefaultValue) +
                    ",\"min\":" + Fmt(pi.Min) +
                    ",\"max\":" + Fmt(pi.Max) +
                    ",\"saved\":" + (pi.Saved ? "true" : "false") +
                    ",\"wheel\":" + (pi.Wheel ? "true" : "false") +
                    "}");
            }

            result.ControllerJson =
                "{" +
                "\"version\":1" +
                ",\"parameters\":[" + string.Join(",", paramsJson) + "]" +
                ",\"layers\":[" + string.Join(",", layersJson) + "]" +
                "}";
            if (result.ActionFiles.Count > 4096 || Encoding.UTF8.GetByteCount(result.ControllerJson) > 32 * 1024 * 1024)
                throw new InvalidDataException("Animator exceeds 4096 actions or 32 MiB");
            if (Encoding.UTF8.GetByteCount(result.WheelLayoutJson ?? "") > 4194304 ||
                Encoding.UTF8.GetByteCount(result.WheelControlsJson ?? "") > 4194304)
                throw new InvalidDataException("Menu exceeds 4 MiB");
            result.LayerCount = layersJson.Count;
            result.ParameterCount = paramMap.Count;
            return result;
        }

        private static string BuildMotionJson(
            Motion motion,
            int depth,
            Dictionary<string, ParamInfo> paramMap,
            BindingIndex bindingsByHash,
            Dictionary<AnimationClip, AnimationClip> controllerOverrides,
            Dictionary<AnimationClip, (string id, bool bones)> clipIdMap,
            string profileId,
            GameObject avatarRoot,
            Animator humanoidAnimator,
            HashSet<string> exportedMeshNames,
            Dictionary<(string mesh, string key), string> morphIdMap,
            Dictionary<(string mesh, string key), float> bakedMorphWeights,
            List<Transform> bones,
            Dictionary<Transform, string> boneNames,
            int[] parentIndices,
            Matrix4x4[] localRestMats,
            Matrix4x4[] globalRestMats,
            Matrix4x4 basis4,
            Matrix4x4 flipZ,
            Func<Vector3, Vector3> worldPointToEngine,
            Dictionary<string, byte[]> actionFiles,
            HashSet<string> exportedClips,
            Dictionary<(Renderer renderer, int submesh), string> slotKeysByRendererSub,
            Func<Material, string> registerSwapMaterial,
            ref bool layerHasBones,
            ref bool isLooping)
        {
            const string empty = "{\"kind\":\"EMPTY\",\"clip\":\"\",\"parameter\":\"\",\"parameterY\":\"\",\"children\":[]}";
            if (motion == null) return empty;
            if (depth > 24) throw new InvalidDataException("Blend tree exceeds depth 24");

            if (motion is AnimationClip rawClip)
            {
                AnimationClip overridden = (controllerOverrides != null && controllerOverrides.TryGetValue(rawClip, out var ov) && ov != null)
                    ? ov : rawClip;
                AnimationClip clip = bindingsByHash.ResolveClip(overridden);
                if (clip == null) return empty;
                if (rawClip.isLooping || clip.isLooping) isLooping = true;
                if (!clipIdMap.TryGetValue(clip, out var cachedClip))
                {
                    var exportedId = ExportClipAsAvanim(bindingsByHash, clip, profileId, avatarRoot, humanoidAnimator, exportedMeshNames, morphIdMap, bakedMorphWeights,
                        bones, boneNames, parentIndices, localRestMats, globalRestMats, basis4, flipZ, worldPointToEngine,
                        actionFiles, exportedClips, slotKeysByRendererSub, registerSwapMaterial, out bool clipHasBones);
                    clipIdMap[clip] = cachedClip = (exportedId, clipHasBones);
                }
                layerHasBones |= cachedClip.bones;
                var curves = new List<string>();
                var bindings = AnimationUtility.GetCurveBindings(clip);
                foreach (var binding in bindings)
                {
                    string parameter = binding.propertyName;
                    if (binding.type != typeof(Animator) || !string.IsNullOrEmpty(binding.path)) continue;
                    if (!paramMap.TryGetValue(parameter, out var target) || target.Type != "FLOAT") continue;
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);
                    if (curve == null || curve.length == 0) continue;
                    int count = curve.length == 1 ? 1 : Mathf.Clamp(Mathf.CeilToInt(clip.length * 30) + 1, 2, 601);
                    var points = new string[count];
                    for (int n = 0; n < count; n++)
                    {
                        float v = curve.Evaluate(count == 1 ? 0 : clip.length * n / (count - 1));
                        target.Min = Mathf.Min(target.Min, v);
                        target.Max = Mathf.Max(target.Max, v);
                        points[n] = Fmt(v);
                    }
                    curves.Add(ExtractedMaterial.JsonStr(target.SafeName) + ":[" + string.Join(",", points) + "]");
                }
                string key = string.IsNullOrEmpty(cachedClip.id) ? "" : "action:" + cachedClip.id;
                return "{\"kind\":\"CLIP\",\"clip\":" + ExtractedMaterial.JsonStr(key) +
                    ",\"replacement\":" + (clip != rawClip ? "true" : "false") +
                    ",\"seconds\":" + Fmt(clip.length) + ",\"curves\":{" + string.Join(",", curves) + "}}";
            }

            if (motion is BlendTree bt)
            {
                var children = bt.children;
                if (children == null || children.Length == 0) return empty;
                string kind = bt.blendType == BlendTreeType.Direct ? "DIRECT"
                            : bt.blendType == BlendTreeType.Simple1D ? "ONE_D" : "TWO_D";
                string pX = paramMap.TryGetValue(bt.blendParameter ?? "", out var piX) ? piX.SafeName : "";
                string pY = paramMap.TryGetValue(bt.blendParameterY ?? "", out var piY) ? piY.SafeName : "";
                if (kind != "DIRECT" && string.IsNullOrEmpty(pX)) return empty;
                if (kind == "TWO_D" && string.IsNullOrEmpty(pY)) kind = "ONE_D";

                var childJson = new List<string>();
                int limit = children.Length;
                if (limit > 1024) throw new InvalidDataException("Blend tree exceeds 1024 children");
                for (int i = 0; i < limit; i++)
                {
                    var ch = children[i];
                    string cm = BuildMotionJson(ch.motion, depth + 1, paramMap, bindingsByHash, controllerOverrides, clipIdMap,
                        profileId, avatarRoot, humanoidAnimator, exportedMeshNames, morphIdMap, bakedMorphWeights,
                        bones, boneNames, parentIndices, localRestMats, globalRestMats, basis4, flipZ, worldPointToEngine,
                        actionFiles, exportedClips, slotKeysByRendererSub, registerSwapMaterial, ref layerHasBones, ref isLooping);
                    string wp = kind == "DIRECT" && paramMap.TryGetValue(ch.directBlendParameter ?? "", out var piW) ? piW.SafeName : "";
                    float x = kind == "ONE_D" ? ch.threshold : ch.position.x;
                    float y = kind == "TWO_D" ? ch.position.y : 0f;
                    childJson.Add("{\"motion\":" + cm + ",\"x\":" + Fmt(x) + ",\"y\":" + Fmt(y) + ",\"weightParameter\":" + ExtractedMaterial.JsonStr(wp) + "}");
                }
                return "{\"kind\":" + ExtractedMaterial.JsonStr(kind) +
                       ",\"clip\":\"\",\"parameter\":" + ExtractedMaterial.JsonStr(pX) +
                       ",\"parameterY\":" + ExtractedMaterial.JsonStr(pY) +
                       ",\"normalizeDirect\":" + (kind != "DIRECT" || (new SerializedObject(bt).FindProperty("m_NormalizedBlendValues")?.boolValue ?? true) ? "true" : "false") +
                       ",\"children\":[" + string.Join(",", childJson) + "]}";
            }

            return empty;
        }

        private static string ExtractParameterDriverJson(List<StateMachineBehaviour> behaviours, Dictionary<string, ParamInfo> paramMap, out string drivers)
        {
            drivers = null;
            var ordered = new List<string>();
            bool complex = false;
            if (behaviours == null || behaviours.Count == 0) return "{}";
            var entries = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (var b in behaviours)
            {
                if (b == null || b.GetType().Name != "VRCAvatarParameterDriver") continue;
                if (!(GetMember(b, "parameters") is IEnumerable list)) continue;
                foreach (object item in list)
                {
                    if (item == null) continue;
                    if (ordered.Count >= 512) throw new InvalidDataException("Too many state drivers");
                    string changeType = (GetMember(item, "type")?.ToString() ?? "Set").ToLowerInvariant();
                    switch (changeType)
                    {
                        case "0": changeType = "set"; break;
                        case "1": changeType = "add"; break;
                        case "2": changeType = "random"; break;
                        case "3": changeType = "copy"; break;
                    }
                    string rawName = GetMember(item, "name") as string;
                    if (string.IsNullOrEmpty(rawName) || !paramMap.TryGetValue(rawName, out var pi)) continue;
                    if (pi.SafeName.StartsWith("game.", StringComparison.OrdinalIgnoreCase)) continue;
                    float val = GetFloatMember(item, "value", 0f);
                    var source = GetMember(item, "source") as string ?? "";
                    paramMap.TryGetValue(source, out var input);
                    if (changeType == "copy" && input == null) continue;
                    if (changeType != "set" && changeType != "add" && changeType != "copy" && changeType != "random") continue;
                    if (pi.Type == "FLOAT" && float.IsFinite(val))
                    {
                        pi.Min = Mathf.Min(pi.Min, Mathf.Clamp(val, -1000f, 0f));
                        pi.Max = Mathf.Max(pi.Max, Mathf.Clamp(val, 1f, 1000f));
                    }
                    else if (pi.Type == "INT" && float.IsFinite(val))
                    {
                        pi.Min = Mathf.Min(pi.Min, Mathf.Clamp(Mathf.Round(val), -255f, 0f));
                        pi.Max = Mathf.Max(pi.Max, Mathf.Clamp(Mathf.Round(val), 1f, 255f));
                    }
                    complex |= changeType != "set" || entries.ContainsKey(pi.SafeName);
                    var op = new StringBuilder("{\"name\":").Append(ExtractedMaterial.JsonStr(pi.SafeName))
                        .Append(",\"op\":").Append(ExtractedMaterial.JsonStr(changeType))
                        .Append(",\"value\":").Append(Fmt(val));
                    if (changeType == "copy")
                    {
                        op.Append(",\"source\":").Append(ExtractedMaterial.JsonStr(input.SafeName));
                        if (GetBoolMember(item, "convertRange", false)) op.Append(",\"convert\":true");
                    }
                    if (changeType == "copy" || changeType == "random")
                    {
                        foreach (var key in new[] {"sourceMin","sourceMax","destMin","destMax","valueMin","valueMax","chance"})
                        {
                            float kv = GetFloatMember(item, key, 0f);
                            op.Append(",\"").Append(key).Append("\":").Append(Fmt(kv));
                            if ((key == "destMin" || key == "destMax" || key == "valueMin" || key == "valueMax") && float.IsFinite(kv))
                            {
                                if (pi.Type == "FLOAT")
                                {
                                    pi.Min = Mathf.Min(pi.Min, Mathf.Clamp(kv, -1000f, 0f));
                                    pi.Max = Mathf.Max(pi.Max, Mathf.Clamp(kv, 1f, 1000f));
                                }
                                else if (pi.Type == "INT")
                                {
                                    pi.Min = Mathf.Min(pi.Min, Mathf.Clamp(Mathf.Round(kv), -255f, 0f));
                                    pi.Max = Mathf.Max(pi.Max, Mathf.Clamp(Mathf.Round(kv), 1f, 255f));
                                }
                            }
                        }
                    }
                    ordered.Add(op.Append("}").ToString());
                    entries[pi.SafeName] = val;
                }
            }
            if (complex)
            {
                drivers = "[" + string.Join(",", ordered) + "]";
                return "{}";
            }
            if (entries.Count == 0) return "{}";
            var sb = new StringBuilder("{");
            int i = 0;
            foreach (var kv in entries)
            {
                if (i++ > 0) sb.Append(",");
                sb.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":").Append(Fmt(kv.Value));
            }
            sb.Append("}");
            return sb.ToString();
        }

        private static void CollectStateMachinesRecursive(AnimatorStateMachine sm, List<ChildAnimatorState> states, List<AnimatorStateMachine> machines)
        {
            if (sm == null || machines.Contains(sm)) return;
            machines.Add(sm);
            if (sm.states != null) states.AddRange(sm.states);
            if (sm.stateMachines != null)
            {
                foreach (var child in sm.stateMachines)
                    if (child.stateMachine != null)
                        CollectStateMachinesRecursive(child.stateMachine, states, machines);
            }
        }

        private static void WalkVrcMenuBfs(
            object rootMenu,
            Dictionary<string, ParamInfo> paramMap,
            List<string> wheelItems,
            List<string> wheelControls,
            Dictionary<string, byte[]> wheelIcons)
        {
            var queue = new Queue<(object menu, string parentId, int depth)>();
            var visited = new HashSet<object>();
            queue.Enqueue((rootMenu, "", 0));
            visited.Add(rootMenu);
            int seq = 0;

            while (queue.Count > 0)
            {
                var (menu, parentId, depth) = queue.Dequeue();
                if (menu == null) continue;
                if (depth > 16) throw new InvalidDataException("Menu exceeds depth 16");
                if (!(GetMember(menu, "controls") is IEnumerable controls)) continue;

                foreach (object ctrl in controls)
                {
                    if (ctrl == null) continue;
                    if (wheelItems.Count >= 4096) throw new InvalidDataException("Menu exceeds 4096 items");
                    string cName = SafeLabel(GetMember(ctrl, "name") as string, "Item");
                    string cType = (GetMember(ctrl, "type")?.ToString() ?? "").ToLowerInvariant();
                    Texture2D iconTex = GetMember(ctrl, "icon") as Texture2D;
                    string iconRef = ExportWheelIcon(iconTex, wheelIcons);

                    if (cType.Contains("submenu") || cType == "103")
                    {
                        object subMenu = GetMember(ctrl, "subMenu");
                        if (subMenu == null || !visited.Add(subMenu)) continue;
                        string menuId = $"vrc_menu_{seq++}";
                        wheelItems.Add(WheelItemJson(menuId, parentId, cName, "MENU", "", iconRef));
                        queue.Enqueue((subMenu, menuId, depth + 1));
                        continue;
                    }

                    bool isRadial = cType.Contains("radial") || cType == "203";
                    bool isTwoAxis = cType.Contains("twoaxis") || cType == "201";
                    bool isFourAxis = cType.Contains("fouraxis") || cType == "202";
                    float ctrlVal = GetFloatMember(ctrl, "value", 1f);

                    // TwoAxisPuppet / FourAxisPuppet: expose ALL authored subParameters as sliders instead of dropping axes 1..3
                    if (isTwoAxis || isFourAxis)
                    {
                        var axes = new List<(string param, string label)>();
                        var axisLabels = new List<string>();
                        if (GetMember(ctrl, "labels") is IEnumerable lblEnum)
                        {
                            foreach (object lObj in lblEnum)
                                axisLabels.Add(SafeLabel(GetMember(lObj, "name") as string, ""));
                        }
                        string[] defaultAxes = isTwoAxis ? new[] { "X", "Y" } : new[] { "Up", "Right", "Down", "Left" };
                        int axIdx = 0;
                        if (GetMember(ctrl, "subParameters") is IEnumerable spEnum)
                        {
                            foreach (object sp in spEnum)
                            {
                                string spn = GetMember(sp, "name") as string;
                                if (!string.IsNullOrEmpty(spn) && paramMap.ContainsKey(spn))
                                {
                                    string lbl = (axIdx < axisLabels.Count && !string.IsNullOrEmpty(axisLabels[axIdx]))
                                        ? axisLabels[axIdx]
                                        : (axIdx < defaultAxes.Length ? defaultAxes[axIdx] : $"Axis {axIdx + 1}");
                                    axes.Add((spn, lbl));
                                }
                                axIdx++;
                            }
                        }
                        if (axes.Count == 0) continue;

                        string gateParamName = ExtractControlParamName(ctrl, "parameter");
                        string targetParent = parentId;
                        if (axes.Count > 1)
                        {
                            string puppetMenuId = $"vrc_menu_{seq++}";
                            wheelItems.Add(WheelItemJson(puppetMenuId, parentId, cName, "MENU", "", iconRef));
                            targetParent = puppetMenuId;
                        }
                        foreach (var (spName, axLabel) in axes)
                        {
                            var spi = paramMap[spName];
                            spi.Wheel = true;
                            if (isTwoAxis && spi.Type == "FLOAT")
                            {
                                spi.Min = Mathf.Min(spi.Min, -1f);
                                spi.Max = Mathf.Max(spi.Max, 1f);
                            }
                            string axActivation = "";
                            if (paramMap.TryGetValue(gateParamName, out var gatePi) && gatePi != spi)
                                axActivation = ",\"gate\":" + ExtractedMaterial.JsonStr(gatePi.SafeName) + ",\"gateValue\":" + Fmt(ctrlVal);
                            string itemLabel = axes.Count > 1 ? axLabel : cName;
                            string ctrlId = $"vrc_c_{seq++}";
                            wheelControls.Add(
                                "{" +
                                "\"id\":" + ExtractedMaterial.JsonStr(ctrlId) +
                                ",\"label\":" + ExtractedMaterial.JsonStr(itemLabel) +
                                ",\"parameter\":" + ExtractedMaterial.JsonStr(spi.SafeName) +
                                ",\"action\":\"SLIDER\"" +
                                ",\"value\":0" + axActivation +
                                "}");
                            wheelItems.Add(WheelItemJson("w_" + ctrlId, targetParent, itemLabel, "CONTROL", ctrlId, iconRef));
                        }
                        continue;
                    }

                    string paramName = isRadial ? "" : ExtractControlParamName(ctrl, "parameter");
                    if (string.IsNullOrEmpty(paramName) && GetMember(ctrl, "subParameters") is IEnumerable subParams)
                    {
                        foreach (object sp in subParams)
                        {
                            string spn = GetMember(sp, "name") as string;
                            if (!string.IsNullOrEmpty(spn)) { paramName = spn; break; }
                        }
                    }
                    if (string.IsNullOrEmpty(paramName) || !paramMap.TryGetValue(paramName, out var pi)) continue;
                    pi.Wheel = true;

                    string actionStr;
                    float outVal = ctrlVal;
                    if (isRadial || pi.Type == "FLOAT")
                    {
                        actionStr = isRadial ? "SLIDER" : "SET";
                        outVal = isRadial ? 0f : Mathf.Clamp(ctrlVal, pi.Min, pi.Max);
                    }
                    else if (pi.Type == "BOOL")
                    {
                        actionStr = "TOGGLE";
                        outVal = 1f;
                    }
                    else if (pi.Type == "INT")
                    {
                        actionStr = "SET";
                        outVal = Mathf.Round(ctrlVal);
                        if (outVal > pi.Max) pi.Max = Mathf.Clamp(outVal, 1f, 255f);
                        if (outVal < pi.Min) pi.Min = Mathf.Clamp(outVal, -255f, 0f);
                    }
                    else
                    {
                        actionStr = "FIRE";
                        outVal = 1f;
                    }

                    string activation = "";
                    if (isRadial && paramMap.TryGetValue(ExtractControlParamName(ctrl, "parameter"), out var gate) && gate != pi)
                        activation = ",\"gate\":" + ExtractedMaterial.JsonStr(gate.SafeName) + ",\"gateValue\":" + Fmt(ctrlVal);
                    string cId = $"vrc_c_{seq++}";
                    wheelControls.Add(
                        "{" +
                        "\"id\":" + ExtractedMaterial.JsonStr(cId) +
                        ",\"label\":" + ExtractedMaterial.JsonStr(cName) +
                        ",\"parameter\":" + ExtractedMaterial.JsonStr(pi.SafeName) +
                        ",\"action\":" + ExtractedMaterial.JsonStr(actionStr) +
                        ",\"value\":" + Fmt(outVal) + activation +
                        "}");
                    wheelItems.Add(WheelItemJson("w_" + cId, parentId, cName, "CONTROL", cId, iconRef));
                }
            }
        }

        private static string ExportWheelIcon(Texture2D tex, Dictionary<string, byte[]> icons)
        {
            if (tex == null) return "";
            var bank = new AnyModelTextureBank(128);
            string fn = bank.ExportTexture(tex, null, Color.white, "vrcicon");
            if (bank.Textures.TryGetValue(fn, out byte[] png))
            {
                if (fn.Length > 48) fn = "ic_" + fn.Substring(fn.Length - 12);
                icons[fn] = png;
                return "file:" + fn;
            }
            return "";
        }

        // Imported clips can carry alternate strings with the same Unity CRC as
        // the original transform path or shape. Never guess on a hash collision.
        private sealed class BindingIndex
        {
            private readonly Dictionary<int, Transform> paths = new Dictionary<int, Transform>();
            private readonly Dictionary<(string,int), string> shapes = new Dictionary<(string,int), string>();
            private readonly Transform root;
            // Use the installed preview provider only for real SDK proxy assets.
            // Never redirect a user clip, including one with the same display name.
            private readonly Dictionary<AnimationClip, AnimationClip> overrides = new Dictionary<AnimationClip, AnimationClip>();
            public AnimationClip ResolveClip(AnimationClip source) => overrides.TryGetValue(source, out var target) ? target : source;
            public void ReadOverrides(IEnumerable<AnimatorController> controllers)
            {
                MethodInfo provider = null;
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    provider = assembly.GetType("BlackStartX.GestureManager.Editor.Modules.Vrc3.Vrc3ProxyOverride")?.GetMethod("OverrideController", new[] { typeof(RuntimeAnimatorController) });
                    if (provider != null) break;
                }
                var missing = new HashSet<AnimationClip>();
                foreach (var controller in controllers)
                {
                    var sdk = new HashSet<AnimationClip>();
                    foreach (var source in controller.animationClips)
                        if (source && AssetDatabase.GetAssetPath(source).StartsWith("Packages/com.vrchat.avatars/Samples/AV3 Demo Assets/Animation/ProxyAnim/", StringComparison.Ordinal))
                            sdk.Add(source);
                    if (sdk.Count == 0) continue;
                    var preview = provider?.Invoke(null, new object[] { controller }) as AnimatorOverrideController;
                    try
                    {
                        if (preview)
                        {
                            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                            preview.GetOverrides(pairs);
                            foreach (var pair in pairs)
                                if (pair.Value && sdk.Contains(pair.Key)) overrides[pair.Key] = pair.Value;
                        }
                        foreach (var source in sdk)
                            if (!overrides.ContainsKey(source)) missing.Add(source);
                    }
                    finally
                    {
                        if (preview && !EditorUtility.IsPersistent(preview)) UnityEngine.Object.DestroyImmediate(preview);
                    }
                }
                if (missing.Count > 0)
                    Debug.LogWarning($"AnyModel: {missing.Count} SDK proxy clips lack preview overrides. Using SDK curves. VRChat client motions may differ.");
            }

            public BindingIndex(GameObject avatar, Dictionary<(string mesh,string key), string> morphs)
            {
                root = avatar.transform;
                foreach (var t in avatar.GetComponentsInChildren<Transform>(true))
                {
                    int id = Animator.StringToHash(AnimationUtility.CalculateTransformPath(t, root));
                    paths[id] = paths.ContainsKey(id) ? null : t;
                }
                foreach (var pair in morphs.Keys)
                {
                    var id = (pair.mesh, Animator.StringToHash(pair.key));
                    shapes[id] = shapes.ContainsKey(id) ? null : pair.key;
                }
            }
            public Transform Resolve(string path)
            {
                if (string.IsNullOrEmpty(path)) return root;
                var exact = root.Find(path);
                if (exact != null) return exact;
                paths.TryGetValue(Animator.StringToHash(path), out var t);
                return t;
            }
            public string Shape(string mesh, string key)
            {
                shapes.TryGetValue((mesh, Animator.StringToHash(key)), out var resolved);
                return resolved ?? key;
            }
        }

        private static string ExportClipAsAvanim(
            BindingIndex bindingsByHash,
            AnimationClip clip,
            string profileId,
            GameObject avatarRoot,
            Animator humanoidAnimator,
            HashSet<string> exportedMeshNames,
            Dictionary<(string mesh, string key), string> morphIdMap,
            Dictionary<(string mesh, string key), float> bakedMorphWeights,
            List<Transform> bones,
            Dictionary<Transform, string> boneNames,
            int[] parentIndices,
            Matrix4x4[] localRestMats,
            Matrix4x4[] globalRestMats,
            Matrix4x4 basis4,
            Matrix4x4 flipZ,
            Func<Vector3, Vector3> worldPointToEngine,
            Dictionary<string, byte[]> actionFiles,
            HashSet<string> usedIds,
            Dictionary<(Renderer renderer, int submesh), string> slotKeysByRendererSub,
            Func<Material, string> registerSwapMaterial,
            out bool exportedBones)
        {
            exportedBones = false;
            var bindings = AnimationUtility.GetCurveBindings(clip) ?? Array.Empty<EditorCurveBinding>();
            var objBindings = (slotKeysByRendererSub != null && registerSwapMaterial != null)
                ? (AnimationUtility.GetObjectReferenceCurveBindings(clip) ?? Array.Empty<EditorCurveBinding>())
                : Array.Empty<EditorCurveBinding>();
            if (bindings.Length == 0 && objBindings.Length == 0) return "";

            var visTracks = new Dictionary<string, AnimationCurve>(StringComparer.Ordinal);
            var morphCurves = new List<(string id, string mesh, string key, float bakedOffset, AnimationCurve curve)>();
            var matFloatTracks = new Dictionary<string, AnimationCurve>(StringComparer.Ordinal);
            var physicsFloatTracks = new Dictionary<string, AnimationCurve>(StringComparer.Ordinal);
            var constraintFloatTracks = new Dictionary<string, AnimationCurve>(StringComparer.Ordinal);
            var seenMorphIds = new HashSet<string>(StringComparer.Ordinal);
            bool hasBodyMuscleCurves = false;
            bool hasHandMuscleCurves = false;
            var explicitTransformBones = new HashSet<int>();
            var keyedBones = new HashSet<int>();
            var humanoid = humanoidAnimator;
            var muscleNames = HumanTrait.MuscleName;
            var humanNames = HumanTrait.BoneName;
            var boneToIndex = new Dictionary<Transform, int>();
            if (bones != null)
            {
                for (int bi = 0; bi < bones.Count; bi++)
                    if (bones[bi] != null && !boneToIndex.ContainsKey(bones[bi]))
                        boneToIndex[bones[bi]] = bi;
            }
            int unresolvedVis = 0, unresolvedMorph = 0, skippedPptr = 0, unmatchedSwap = 0;
            string firstUnresolved = null;
            bool allPoseCurvesConstant = true;

            foreach (var b in bindings)
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, b);
                if (curve == null) continue;

                // GameObject active toggle OR Renderer enable toggle -> AnyModel mesh visibility track!
                if (b.propertyName == "m_IsActive" || (b.propertyName == "m_Enabled" && typeof(Renderer).IsAssignableFrom(b.type)))
                {
                    Transform t = bindingsByHash.Resolve(b.path);
                    if (t != null)
                    {
                        bool enabledTrack = b.propertyName == "m_Enabled";
                        foreach (var r in enabledTrack ? t.GetComponents<Renderer>() : t.GetComponentsInChildren<Renderer>(true))
                        {
                            if (!RendererNames.TryGetValue(r, out string mName)) continue;
                            if (exportedMeshNames.Contains(mName))
                                visTracks[Gate(r,t,mName,enabledTrack)] = curve;
                        }
                    }
                    else
                    {
                        unresolvedVis++;
                        if (firstUnresolved == null) firstUnresolved = $"{b.path}/{b.propertyName}";
                    }
                }
                // BlendShape animation -> AnyModel morph track!
                else if (b.propertyName != null && b.propertyName.StartsWith("blendShape.", StringComparison.Ordinal))
                {
                    string keyName = b.propertyName.Substring("blendShape.".Length);
                    var shapeTarget = bindingsByHash.Resolve(b.path);
                    var renderer = shapeTarget ? shapeTarget.GetComponent<SkinnedMeshRenderer>() : null;
                    if (!renderer || !RendererNames.TryGetValue(renderer,out string mName))
                    {
                        unresolvedMorph++;
                        if (firstUnresolved == null) firstUnresolved = $"{b.path}/{b.propertyName}";
                        continue;
                    }
                    if (!morphIdMap.ContainsKey((mName, keyName))) keyName = bindingsByHash.Shape(mName, keyName);
                    if (morphIdMap.TryGetValue((mName, keyName), out string tid) && seenMorphIds.Add(tid) && morphCurves.Count < 2048)
                    {
                        float baked = bakedMorphWeights.TryGetValue((mName, keyName), out float bw) ? bw : 0f;
                        morphCurves.Add((tid, mName, keyName, baked, curve));
                    }
                }
                // Real Humanoid muscle / root curves ONLY (ignore Animator float parameter curves like Go/FloatSmooth!)
                else if (b.type == typeof(Animator))
                {
                    if (IsHumanoidMuscleProp(b.propertyName, out bool isFingerOnly))
                    {
                        if (!IsConstantCurve(curve)) allPoseCurvesConstant = false;
                        // A constant muscle is an explicit override even at the reference pose.
                        int muscle = Array.IndexOf(muscleNames, b.propertyName);
                        if (muscle >= 0 && humanoid && humanoid.isHuman)
                        {
                            int human = HumanTrait.BoneFromMuscle(muscle);
                            if (human >= 0 && human < humanNames.Length &&
                                Enum.TryParse<HumanBodyBones>(humanNames[human].Replace(" ", ""), out var role) &&
                                role != HumanBodyBones.LastBone)
                            {
                                var ht = humanoid.GetBoneTransform(role);
                                if (ht != null && boneToIndex.TryGetValue(ht, out int index))
                                    keyedBones.Add(index);
                            }
                        }
                        if (isFingerOnly) hasHandMuscleCurves = true;
                        else hasBodyMuscleCurves = true;
                    }
                }
                // Explicit Transform bone curves (e.g., Glasses slide, ears, tail, props)
                else if (b.type == typeof(Transform) && b.propertyName != null
                         && (b.propertyName.StartsWith("m_LocalPosition", StringComparison.Ordinal)
                             || b.propertyName.StartsWith("m_LocalRotation", StringComparison.Ordinal)
                             || b.propertyName.StartsWith("localEulerAngles", StringComparison.Ordinal)
                             || b.propertyName.StartsWith("m_LocalScale", StringComparison.Ordinal)))
                {
                    if (!IsConstantCurve(curve)) allPoseCurvesConstant = false;
                    Transform t = bindingsByHash.Resolve(b.path);
                    if (t != null && boneToIndex.TryGetValue(t, out int bIdx))
                        explicitTransformBones.Add(bIdx);
                }
                // Material dissolve & HSVG parameter curves (lilToon material._DissolveParams.x/y/z/w, material._MainTexHSVG.x/y/z/w)
                else if (b.propertyName != null
                         && (b.propertyName.StartsWith("material._DissolveParams.", StringComparison.Ordinal)
                             || b.propertyName.StartsWith("material._MainTexHSVG.", StringComparison.Ordinal))
                         && b.type != null && typeof(Renderer).IsAssignableFrom(b.type) && slotKeysByRendererSub != null)
                {
                    bool isHsvg = b.propertyName.StartsWith("material._MainTexHSVG.", StringComparison.Ordinal);
                    char comp = b.propertyName[b.propertyName.Length - 1];
                    string dProp = isHsvg
                        ? (comp == 'x' ? "hsvgX" : comp == 'y' ? "hsvgY" : comp == 'z' ? "hsvgZ" : comp == 'w' ? "hsvgW" : null)
                        : (comp == 'x' ? "dissolveX" : comp == 'y' ? "dissolveY" : comp == 'z' ? "dissolveZ" : comp == 'w' ? "dissolveW" : null);
                    if (dProp != null)
                    {
                        Transform t = bindingsByHash.Resolve(b.path);
                        if (t != null)
                        {
                            foreach (var r in t.GetComponents<Renderer>())
                            {
                                int subCount = r.sharedMaterials != null ? r.sharedMaterials.Length : 1;
                                for (int sm = 0; sm < subCount; sm++)
                                    if (slotKeysByRendererSub.TryGetValue((r, sm), out string slotKey))
                                        matFloatTracks[slotKey + "|" + dProp] = curve;
                            }
                        }
                    }
                }
                // VRCPhysBone animated overrides (spring, maxAngleX, maxAngleZ, m_Enabled -> pbKey|prop)
                else if (b.type != null && b.type.Name == "VRCPhysBone" && b.propertyName != null
                         && (b.propertyName == "spring" || b.propertyName == "maxAngleX" || b.propertyName == "maxAngleZ" || b.propertyName == "m_Enabled"))
                {
                    Transform t = bindingsByHash.Resolve(b.path);
                    string pbKey = t != null ? AnyModelConstraints.RelativePath(avatarRoot.transform, t) : b.path;
                    if (string.IsNullOrEmpty(pbKey) && t != null) pbKey = t.name;
                    string prop = b.propertyName == "m_Enabled" ? "enabled" : b.propertyName;
                    if (!string.IsNullOrEmpty(pbKey)) physicsFloatTracks[pbKey + "|" + prop] = curve;
                }
                // Dynamic Constraint curves (IsActive, m_Active, m_Enabled, GlobalWeight, m_Weight, FreezeToWorld, Sources.sourceN.Weight)
                else if (b.type != null && b.propertyName != null
                         && (b.type.Name == "VRCParentConstraint" || b.type.Name == "VRCPositionConstraint"
                             || b.type.Name == "VRCRotationConstraint" || b.type.Name == "VRCAimConstraint"
                             || b.type.Name == "ParentConstraint" || b.type.Name == "PositionConstraint"
                             || b.type.Name == "RotationConstraint" || b.type.Name == "AimConstraint"))
                {
                    string cProp = null;
                    string pn = b.propertyName;
                    if (pn == "IsActive" || pn == "m_Active") cProp = "active";
                    else if (pn == "m_Enabled") cProp = "enabled";
                    else if (pn == "GlobalWeight" || pn == "m_Weight") cProp = "weight";
                    else if (pn == "FreezeToWorld") cProp = "freeze";
                    else if (pn.StartsWith("Sources.source", StringComparison.Ordinal) && pn.EndsWith(".Weight", StringComparison.Ordinal))
                        cProp = "src" + pn.Substring("Sources.source".Length, pn.Length - "Sources.source".Length - ".Weight".Length);
                    else if (pn.StartsWith("m_Sources.Array.data[", StringComparison.Ordinal) && pn.EndsWith("].weight", StringComparison.Ordinal))
                        cProp = "src" + pn.Substring("m_Sources.Array.data[".Length, pn.Length - "m_Sources.Array.data[".Length - "].weight".Length);
                    if (cProp != null)
                    {
                        Transform t = bindingsByHash.Resolve(b.path);
                        string rel = t != null ? AnyModelConstraints.RelativePath(avatarRoot.transform, t) : b.path;
                        if (string.IsNullOrEmpty(rel) && t != null) rel = t.name;
                        string lookup = rel + "|" + b.type.Name;
                        if (!ConstraintKeyByPathAndType.TryGetValue(lookup, out string ruleKey)) ruleKey = lookup;
                        if (ActiveConstraintKeys.Count == 0 || ActiveConstraintKeys.Contains(ruleKey))
                            constraintFloatTracks[ruleKey + "|" + cProp] = curve;
                    }
                }
            }

            // Object-reference material swaps (m_Materials.Array.data[N] or m_Materials[N]) -> AnyModel materialSwaps track!
            var matSwapTracks = new Dictionary<string, ObjectReferenceKeyframe[]>(StringComparer.Ordinal);
            foreach (var ob in objBindings)
            {
                string prop = ob.propertyName ?? "";
                int openBracket = prop.IndexOf('[');
                int closeBracket = openBracket >= 0 ? prop.IndexOf(']', openBracket + 1) : -1;
                bool isMatProp = prop.IndexOf("m_Materials", StringComparison.OrdinalIgnoreCase) >= 0 && openBracket >= 0 && closeBracket > openBracket + 1;
                if (!isMatProp || (ob.type != null && !typeof(Renderer).IsAssignableFrom(ob.type)))
                {
                    skippedPptr++;
                    continue;
                }
                if (!int.TryParse(prop.Substring(openBracket + 1, closeBracket - openBracket - 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int matSlot) || matSlot < 0) continue;
                var keyframes = AnimationUtility.GetObjectReferenceCurve(clip, ob);
                if (keyframes == null || keyframes.Length == 0) continue;
                Transform t = bindingsByHash.Resolve(ob.path);
                if (t == null)
                {
                    unmatchedSwap++;
                    if (firstUnresolved == null) firstUnresolved = $"{ob.path}/{prop}";
                    continue;
                }
                bool matchedAny = false;
                foreach (var r in t.GetComponents<Renderer>())
                {
                    if (slotKeysByRendererSub.TryGetValue((r, matSlot), out string slotKey))
                    {
                        matSwapTracks[slotKey] = keyframes;
                        matchedAny = true;
                    }
                }
                if (!matchedAny)
                {
                    unmatchedSwap++;
                    if (firstUnresolved == null) firstUnresolved = $"{ob.path}[{matSlot}]";
                }
            }
            if (unresolvedVis > 0 || unresolvedMorph > 0 || unmatchedSwap > 0)
            {
                Debug.LogWarning($"AnyModel: {clip.name} skipped unresolved bindings (vis={unresolvedVis}, morph={unresolvedMorph}, matSwap={unmatchedSwap}, nonMatPptr={skippedPptr}, sample={firstUnresolved})");
            }

            bool hasBoneCurves = hasBodyMuscleCurves || hasHandMuscleCurves || explicitTransformBones.Count > 0;
            bool hasExtraFloats = matFloatTracks.Count > 0 || physicsFloatTracks.Count > 0 || constraintFloatTracks.Count > 0;
            if (visTracks.Count == 0 && morphCurves.Count == 0 && matSwapTracks.Count == 0 && !hasExtraFloats && !hasBoneCurves) return "";

            string baseId = MakeSafeId("fx_" + clip.name, 52);
            string id = baseId;
            int n = 1;
            while (!usedIds.Add(id)) id = $"{baseId}_{n++}";

            // Keep single-frame active-state keys crisp; sample long float-only slider clips (e.g. 100s HSVG/Wiggle) at 5 Hz.
            bool floatOnlyLong = clip.length >= 10f && visTracks.Count == 0 && matSwapTracks.Count == 0 && !hasBoneCurves && morphCurves.Count == 0 && hasExtraFloats;
            float rate = floatOnlyLong ? 5f
                : (visTracks.Count > 0 || matSwapTracks.Count > 0 || hasExtraFloats || (morphCurves.Count > 0 && clip.length < 1f)
                    ? Mathf.Clamp(Mathf.Round(clip.frameRate), 30f, 60f) : 30f);
            if (clip.length > 600f)
            {
                Debug.LogWarning("[AnyModel] Skipping clip longer than 600s: " + clip.name);
                return "";
            }
            float duration = Mathf.Max(clip.length, 1f / rate);
            int frameCount = Mathf.Clamp(Mathf.RoundToInt(duration * rate) + 1, 2, 36001);
            duration = (frameCount - 1) / rate;

            // Sample skeletal / Humanoid bone poses if clip animates bones
            var exportedBoneIndices = new List<int>();
            byte[] poseBin = Array.Empty<byte>();
            var fingerTransforms = new HashSet<Transform>();
            if (hasHandMuscleCurves && humanoid && humanoid.isHuman)
            {
                foreach (HumanBodyBones role in Enum.GetValues(typeof(HumanBodyBones)))
                {
                    if (role == HumanBodyBones.LeftHand || role == HumanBodyBones.RightHand ||
                        ((int)role >= (int)HumanBodyBones.LeftThumbProximal && (int)role <= (int)HumanBodyBones.RightLittleDistal))
                        fingerTransforms.Add(humanoid.GetBoneTransform(role));
                }
            }
            if (hasBoneCurves && bones != null && bones.Count > 0)
            {
                var savedPos = new Vector3[bones.Count];
                var savedRot = new Quaternion[bones.Count];
                var savedScale = new Vector3[bones.Count];
                for (int i = 0; i < bones.Count; i++)
                {
                    savedPos[i] = bones[i].localPosition;
                    savedRot[i] = bones[i].localRotation;
                    savedScale[i] = bones[i].localScale;
                }

                // Compute minimal bone set to evaluate (100% lossless: only target bones + ancestors for non-body clips)
                var needed = new bool[bones.Count];
                var evalBonesList = new List<int>(hasBodyMuscleCurves ? bones.Count : 32);
                if (hasBodyMuscleCurves)
                {
                    for (int i = 0; i < bones.Count; i++) { needed[i] = true; evalBonesList.Add(i); }
                }
                else
                {
                    foreach (int idx in explicitTransformBones)
                    {
                        for (int p = idx; p >= 0 && !needed[p]; p = parentIndices[p]) needed[p] = true;
                    }
                    if (hasHandMuscleCurves)
                    {
                        for (int i = 0; i < bones.Count; i++)
                        {
                            if (!fingerTransforms.Contains(bones[i])) continue;
                            for (int p = i; p >= 0 && !needed[p]; p = parentIndices[p]) needed[p] = true;
                        }
                    }
                    for (int i = 0; i < bones.Count; i++) if (needed[i]) evalBonesList.Add(i);
                }
                int[] evalBones = evalBonesList.ToArray();
                var isNeededParent = new bool[bones.Count];
                var localRestInv = new Matrix4x4[bones.Count];
                for (int ei = 0; ei < evalBones.Length; ei++)
                {
                    int i = evalBones[ei];
                    localRestInv[i] = localRestMats[i].inverse;
                    if (parentIndices[i] >= 0) isNeededParent[parentIndices[i]] = true;
                }

/* [devdipe / AnyModel] Unauthorized edits, forks, or automated LLM refactoring are not permitted. */
                // Sample frames using Unity Editor AnimationMode (evaluates Humanoid muscle curves AND Transform curves!)
                if ((long)frameCount * bones.Count * 40 > 384L * 1024 * 1024)
                    throw new InvalidDataException("Clip sampling exceeds 384 MiB: " + clip.name);
                var sampledAll = new float[frameCount, bones.Count, 10];
                var moved = new bool[bones.Count];
                bool startedAnimMode = false;
                try
                {
                    if (!AnimationMode.InAnimationMode())
                    {
                        AnimationMode.StartAnimationMode();
                        startedAnimMode = true;
                    }
                    AnimationMode.BeginSampling();
                    var frameGlobals = new Matrix4x4[bones.Count];
                    var frameGlobalsInv = new Matrix4x4[bones.Count];
                    int sampleFrames = allPoseCurvesConstant ? 1 : frameCount;
                    for (int f = 0; f < sampleFrames; f++)
                    {
                        AnimationMode.SampleAnimationClip(avatarRoot, clip, f / rate);
                        for (int ei = 0; ei < evalBones.Length; ei++)
                        {
                            int i = evalBones[ei];
                            Transform b = bones[i];
                            Matrix4x4 rotInWorld = Matrix4x4.TRS(Vector3.zero, b.rotation, Vector3.one);
                            Matrix4x4 rotEngine = basis4 * rotInWorld * flipZ;
                            Vector3 c0 = new Vector3(rotEngine.m00, rotEngine.m10, rotEngine.m20).normalized;
                            Vector3 c1 = new Vector3(rotEngine.m01, rotEngine.m11, rotEngine.m21).normalized;
                            Vector3 c2 = Vector3.Cross(c0, c1).normalized;
                            c1 = Vector3.Cross(c2, c0).normalized;
                            Vector3 posEngine = worldPointToEngine(b.position);
                            Matrix4x4 g = Matrix4x4.identity;
                            g.m00 = c0.x; g.m01 = c1.x; g.m02 = c2.x; g.m03 = posEngine.x;
                            g.m10 = c0.y; g.m11 = c1.y; g.m12 = c2.y; g.m13 = posEngine.y;
                            g.m20 = c0.z; g.m21 = c1.z; g.m22 = c2.z; g.m23 = posEngine.z;
                            frameGlobals[i] = g;
                            if (isNeededParent[i]) frameGlobalsInv[i] = g.inverse;
                        }
                        for (int ei = 0; ei < evalBones.Length; ei++)
                        {
                            int i = evalBones[ei];
                            Matrix4x4 curLocal = parentIndices[i] >= 0 ? frameGlobalsInv[parentIndices[i]] * frameGlobals[i] : frameGlobals[i];
                            Matrix4x4 delta = localRestInv[i] * curLocal;
                            Vector3 dp = new Vector3(delta.m03, delta.m13, delta.m23);
                            Quaternion dq = delta.rotation;
                            if (dq.w < 0f) dq = new Quaternion(-dq.x, -dq.y, -dq.z, -dq.w);
                            Vector3 curScale = bones[i].localScale;
                            Vector3 restScale = savedScale[i];
                            float sx = Mathf.Abs(restScale.x) > 1e-5f ? Mathf.Clamp(Mathf.Abs(curScale.x / restScale.x), 0.001f, 99f) : 1f;
                            float sy = Mathf.Abs(restScale.y) > 1e-5f ? Mathf.Clamp(Mathf.Abs(curScale.y / restScale.y), 0.001f, 99f) : 1f;
                            float sz = Mathf.Abs(restScale.z) > 1e-5f ? Mathf.Clamp(Mathf.Abs(curScale.z / restScale.z), 0.001f, 99f) : 1f;
                            sampledAll[f, i, 0] = dp.x; sampledAll[f, i, 1] = dp.y; sampledAll[f, i, 2] = dp.z;
                            sampledAll[f, i, 3] = dq.x; sampledAll[f, i, 4] = dq.y; sampledAll[f, i, 5] = dq.z; sampledAll[f, i, 6] = dq.w;
                            sampledAll[f, i, 7] = sx; sampledAll[f, i, 8] = sy; sampledAll[f, i, 9] = sz;
                            if (dp.sqrMagnitude > 0.002f || Mathf.Abs(dq.x) > 0.002f || Mathf.Abs(dq.y) > 0.002f || Mathf.Abs(dq.z) > 0.002f
                                || Mathf.Abs(sx - 1f) > 0.002f || Mathf.Abs(sy - 1f) > 0.002f || Mathf.Abs(sz - 1f) > 0.002f)
                                moved[i] = true;
                        }
                    }
                    if (allPoseCurvesConstant && frameCount > 1)
                    {
                        for (int f = 1; f < frameCount; f++)
                            for (int ei = 0; ei < evalBones.Length; ei++)
                            {
                                int i = evalBones[ei];
                                for (int k = 0; k < 10; k++) sampledAll[f, i, k] = sampledAll[0, i, k];
                            }
                    }
                    AnimationMode.EndSampling();
                }
                finally
                {
                    if (startedAnimMode && AnimationMode.InAnimationMode())
                        AnimationMode.StopAnimationMode();
                    for (int i = 0; i < bones.Count; i++)
                    {
                        bones[i].localPosition = savedPos[i];
                        bones[i].localRotation = savedRot[i];
                        bones[i].localScale = savedScale[i];
                    }
                }

                // Filter exported bones strictly by what the clip actually targets!
                // Prevents AnimationMode.SampleAnimationClip's default Unity muscle reset from baking 39 bogus body bones into Glasses/Hand/Param clips!
                for (int i = 0; i < bones.Count; i++)
                {
                    if (!moved[i] && !keyedBones.Contains(i) && !explicitTransformBones.Contains(i)) continue;
                    if (hasBodyMuscleCurves)
                    {
                        exportedBoneIndices.Add(i);
                    }
                    else if (explicitTransformBones.Contains(i))
                    {
                        exportedBoneIndices.Add(i);
                    }
                    else if (hasHandMuscleCurves && fingerTransforms.Contains(bones[i]))
                    {
                        exportedBoneIndices.Add(i);
                    }
                }

                if (exportedBoneIndices.Count > 0)
                {
                    exportedBones = true;
                    using (var ms = new MemoryStream(frameCount * exportedBoneIndices.Count * 10 * 4))
                    using (var bw = new BinaryWriter(ms))
                    {
                        for (int f = 0; f < frameCount; f++)
                            for (int bi = 0; bi < exportedBoneIndices.Count; bi++)
                            {
                                int idx = exportedBoneIndices[bi];
                                for (int k = 0; k < 10; k++) bw.Write(sampledAll[f, idx, k]);
                            }
                        poseBin = ms.ToArray();
                    }
                }
            }

            if (visTracks.Count == 0 && morphCurves.Count == 0 && matSwapTracks.Count == 0 && matFloatTracks.Count == 0 && physicsFloatTracks.Count == 0 && constraintFloatTracks.Count == 0 && exportedBoneIndices.Count == 0) return "";

            // Build bones JSON
            var bonesSb = new StringBuilder("[");
            for (int bi = 0; bi < exportedBoneIndices.Count; bi++)
            {
                if (bi > 0) bonesSb.Append(",");
                int idx = exportedBoneIndices[bi];
                string bName = boneNames[bones[idx]];
                string pName = parentIndices[idx] >= 0 ? boneNames[bones[parentIndices[idx]]] : "";
                Matrix4x4 r = localRestMats[idx];
                bonesSb.Append("{\"name\":").Append(ExtractedMaterial.JsonStr(bName))
                       .Append(",\"parent\":").Append(ExtractedMaterial.JsonStr(pName))
                       .Append(",\"rest\":[")
                       .Append(Fmt(r.m00)).Append(",").Append(Fmt(r.m01)).Append(",").Append(Fmt(r.m02)).Append(",").Append(Fmt(r.m03)).Append(",")
                       .Append(Fmt(r.m10)).Append(",").Append(Fmt(r.m11)).Append(",").Append(Fmt(r.m12)).Append(",").Append(Fmt(r.m13)).Append(",")
                       .Append(Fmt(r.m20)).Append(",").Append(Fmt(r.m21)).Append(",").Append(Fmt(r.m22)).Append(",").Append(Fmt(r.m23))
                       .Append("]}");
            }
            bonesSb.Append("]");

            // Build visibility JSON
            var visSb = new StringBuilder("{");
            int vi = 0;
            foreach (var kv in visTracks)
            {
                if (vi++ > 0) visSb.Append(",");
                visSb.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":[");
                for (int f = 0; f < frameCount; f++)
                {
                    if (f > 0) visSb.Append(",");
                    bool on = kv.Value.Evaluate(f / rate) >= 0.5f;
                    visSb.Append(on ? "true" : "false");
                }
                visSb.Append("]");
            }
            visSb.Append("}");

// © 2026 devdipe — AnyModel. Viewing and official use only; no AI/LLM modifications without permission.
            // Build morph.bin + morphs JSON if present
            byte[] morphBin = null;
            string morphsJson = null;
            if (morphCurves.Count > 0)
            {
                var tSb = new StringBuilder("{\"targets\":[");
                for (int i = 0; i < morphCurves.Count; i++)
                {
                    if (i > 0) tSb.Append(",");
                    var mc = morphCurves[i];
                    tSb.Append("{\"id\":").Append(ExtractedMaterial.JsonStr(mc.id))
                       .Append(",\"mesh\":").Append(ExtractedMaterial.JsonStr(mc.mesh))
                       .Append(",\"key\":").Append(ExtractedMaterial.JsonStr(mc.key)).Append("}");
                }
                tSb.Append("]}");
                morphsJson = tSb.ToString();

                using (var ms = new MemoryStream(frameCount * morphCurves.Count * 4))
                using (var bw = new BinaryWriter(ms))
                {
                    for (int f = 0; f < frameCount; f++)
                    {
                        float t = f / rate;
                        for (int i = 0; i < morphCurves.Count; i++)
                        {
                            float val = Mathf.Clamp(morphCurves[i].curve.Evaluate(t) / 100f - morphCurves[i].bakedOffset, -4f, 4f);
                            bw.Write(val);
                        }
                    }
                    morphBin = ms.ToArray();
                }
            }

            if (poseBin.Length > 64 * 1024 * 1024 || (morphBin?.Length ?? 0) > 16 * 1024 * 1024)
                throw new InvalidDataException("Animation track data exceeds runtime budget: " + clip.name);
            var manifest = new StringBuilder(512);
            manifest.Append("{");
            manifest.Append("\"version\":1");
            manifest.Append(",\"id\":").Append(ExtractedMaterial.JsonStr(id));
            manifest.Append(",\"name\":").Append(ExtractedMaterial.JsonStr(SafeLabel(clip.name, id)));
            manifest.Append(",\"profile\":").Append(ExtractedMaterial.JsonStr(profileId));
            manifest.Append(",\"mode\":\"button\",\"scope\":\"overlay\"");
            manifest.Append(",\"loop\":").Append(clip.isLooping ? "true" : "false");
            manifest.Append(",\"duration\":").Append(Fmt(duration));
            manifest.Append(",\"sampleRate\":").Append(Fmt(rate));
            manifest.Append(",\"frameCount\":").Append(frameCount);
            manifest.Append(",\"baseGameplay\":false,\"origin\":\"floor\"");
            manifest.Append(",\"explicitTracks\":true,\"bones\":").Append(bonesSb);
            manifest.Append(",\"visibility\":").Append(visSb);
            string matSwapsJson = null;
            if (matSwapTracks.Count > 0)
            {
                var swSb = new StringBuilder("{");
                int swi = 0;
                foreach (var kv in matSwapTracks)
                {
                    var kfs = kv.Value;
                    var frameIds = new string[frameCount];
                    bool anyValid = false;
                    int ki = 0;
                    for (int f = 0; f < frameCount; f++)
                    {
                        float t = f / rate;
                        while (ki + 1 < kfs.Length && kfs[ki + 1].time <= t + 1e-5f) ki++;
                        var mat = kfs[ki].value as Material;
                        string matKey = mat != null ? registerSwapMaterial(mat) : "";
                        frameIds[f] = matKey ?? "";
                        if (!string.IsNullOrEmpty(frameIds[f])) anyValid = true;
                    }
                    if (!anyValid) continue;
                    if (swi++ > 0) swSb.Append(",");
                    swSb.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":[");
                    for (int f = 0; f < frameCount; f++)
                    {
                        if (f > 0) swSb.Append(",");
                        swSb.Append(ExtractedMaterial.JsonStr(frameIds[f]));
                    }
                    swSb.Append("]");
                }
                swSb.Append("}");
                if (swi > 0) matSwapsJson = swSb.ToString();
            }

            if (morphsJson != null) manifest.Append(",\"morphs\":").Append(morphsJson);
            if (matSwapsJson != null) manifest.Append(",\"materialSwaps\":").Append(matSwapsJson);
            if (matFloatTracks.Count > 0)
            {
                var mfSb = new StringBuilder("{");
                int mfi = 0;
                foreach (var kv in matFloatTracks)
                {
                    if (mfi++ > 0) mfSb.Append(",");
                    mfSb.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":[");
                    for (int f = 0; f < frameCount; f++)
                    {
                        if (f > 0) mfSb.Append(",");
                        mfSb.Append(Fmt(kv.Value.Evaluate(f / rate)));
                    }
                    mfSb.Append("]");
                }
                mfSb.Append("}");
                manifest.Append(",\"materialFloats\":").Append(mfSb);
            }
            if (physicsFloatTracks.Count > 0)
            {
                var pfSb = new StringBuilder("{");
                int pfi = 0;
                foreach (var kv in physicsFloatTracks)
                {
                    if (pfi++ > 0) pfSb.Append(",");
                    pfSb.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":[");
                    for (int f = 0; f < frameCount; f++)
                    {
                        if (f > 0) pfSb.Append(",");
                        pfSb.Append(Fmt(kv.Value.Evaluate(f / rate)));
                    }
                    pfSb.Append("]");
                }
                pfSb.Append("}");
                manifest.Append(",\"physicsFloats\":").Append(pfSb);
            }
            if (constraintFloatTracks.Count > 0)
            {
                var cfSb = new StringBuilder("{");
                int cfi = 0;
                foreach (var kv in constraintFloatTracks)
                {
                    if (cfi++ > 0) cfSb.Append(",");
                    cfSb.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":[");
                    for (int f = 0; f < frameCount; f++)
                    {
                        if (f > 0) cfSb.Append(",");
                        cfSb.Append(Fmt(kv.Value.Evaluate(f / rate)));
                    }
                    cfSb.Append("]");
                }
                cfSb.Append("}");
                manifest.Append(",\"constraintFloats\":").Append(cfSb);
            }
            manifest.Append("}");

            using (var ms = new MemoryStream())
            {
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
                {
                    WriteEntry(zip, "manifest.json", Encoding.UTF8.GetBytes(manifest.ToString()));
                    WriteEntry(zip, "pose.bin", poseBin);
                    if (morphBin != null) WriteEntry(zip, "morph.bin", morphBin);
                }
                actionFiles[id + ".avanim"] = ms.ToArray();
            }
            return id;
        }

        private static List<AnimatorController> FindVrcControllers(
            Component desc,
            Animator fallbackAnimator,
            out List<string> roles,
            out List<Dictionary<AnimationClip, AnimationClip>> perControllerOverrides)
        {
            var result = new List<AnimatorController>();
            var roleList = new List<string>();
            var overrideList = new List<Dictionary<AnimationClip, AnimationClip>>();

            void TryAddRuntimeController(RuntimeAnimatorController rac, string role)
            {
                if (rac == null) return;
                var ovMap = new Dictionary<AnimationClip, AnimationClip>();
                RuntimeAnimatorController cur = rac;
                int guard = 0;
                while (cur is AnimatorOverrideController aoc && guard++ < 8)
                {
                    var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                    aoc.GetOverrides(pairs);
                    foreach (var pair in pairs)
                    {
                        if (pair.Key != null && pair.Value != null && !ovMap.ContainsKey(pair.Key))
                            ovMap[pair.Key] = pair.Value;
                    }
                    cur = aoc.runtimeAnimatorController;
                }
                if (cur is AnimatorController ac)
                {
                    roleList.Add(role);
                    result.Add(ac);
                    overrideList.Add(ovMap);
                }
            }

            // Export VRChat Base Playable Layers (Base -> Gesture -> Action -> FX).
            // Supports both AnimatorController and AnimatorOverrideController.
            if (desc != null)
            {
                string[] wanted = { "Base", "0", "Gesture", "2", "Action", "3", "FX", "5" };
                if (GetMember(desc, "baseAnimationLayers") is IEnumerable layers)
                {
                    foreach (string w in wanted)
                    {
                        foreach (object layer in layers)
                        {
                            if (layer == null) continue;
                            string typeStr = GetMember(layer, "type")?.ToString() ?? "";
                            if (typeStr.Equals(w, StringComparison.OrdinalIgnoreCase))
                            {
                                if (GetMember(layer, "animatorController") is RuntimeAnimatorController rac)
                                    TryAddRuntimeController(rac, wanted[Array.IndexOf(wanted, w) & ~1]);
                            }
                        }
                    }
                }
            }

            // Universal fallback for non-VRChat Unity Humanoid avatars (or VRC avatars with only Animator.runtimeAnimatorController)
            if (result.Count == 0 && fallbackAnimator != null && fallbackAnimator.runtimeAnimatorController != null)
            {
                TryAddRuntimeController(fallbackAnimator.runtimeAnimatorController, "Base");
            }

            roles = roleList;
            perControllerOverrides = overrideList;
            return result;
        }

        private static void AddGameParameters(List<string> list)
        {
            list.Add("{\"name\":\"game.State\",\"type\":\"INT\",\"value\":0,\"min\":0,\"max\":64,\"saved\":false,\"wheel\":false}");
            string[] names = { "Speed", "MoveX", "MoveY", "VerticalSpeed", "Grounded", "Sprinting", "Crouching", "Swimming", "Flying", "Sleeping", "UsingItem", "Attacking" };
            foreach (string n in names)
            {
                bool isFloat = n == "Speed" || n == "MoveX" || n == "MoveY" || n == "VerticalSpeed";
                list.Add("{\"name\":\"game." + n + "\",\"type\":\"" + (isFloat ? "FLOAT" : "BOOL") + "\",\"value\":0,\"min\":-100,\"max\":100,\"saved\":false,\"wheel\":false}");
            }
        }

        private static string BuildDefaultMovementLayerJson()
        {
            string[] states = { "idle", "walk", "walk_backward", "run", "crouch_idle", "crouch_walk", "jump_start", "jump_loop", "jump_land", "attack_empty", "attack_item", "swim", "fly", "elytra", "sit", "sleep" };
            var sList = new List<string>();
            var tList = new List<string>();
            for (int i = 0; i < states.Length; i++)
            {
                string n = states[i];
                bool sync = n == "walk" || n == "walk_backward" || n == "run" || n == "crouch_walk";
                bool loop = !(n == "jump_start" || n == "jump_land" || n == "attack_empty" || n == "attack_item");
                sList.Add("{\"id\":\"" + n + "\",\"name\":\"" + n + "\",\"timeParameter\":\"\",\"motion\":{\"kind\":\"CLIP\",\"clip\":\"base:" + n + "\",\"parameter\":\"\",\"parameterY\":\"\",\"children\":[]},\"speed\":1,\"loop\":" + (loop ? "true" : "false") + ",\"syncPhase\":" + (sync ? "true" : "false") + ",\"x\":" + ((i % 4) * 156) + ",\"y\":" + ((i / 4) * 80) + ",\"enter\":{}}");
                tList.Add("{\"id\":\"mv_" + i + "\",\"from\":\"ANY\",\"to\":\"" + n + "\",\"conditions\":[{\"parameter\":\"game.State\",\"op\":\"==\",\"value\":" + i + "}],\"duration\":0.175,\"exitTime\":1,\"offset\":0,\"hasExitTime\":false,\"interrupt\":true,\"self\":false}");
            }
            return "{\"id\":\"movement\",\"name\":\"Movement\",\"entry\":\"idle\",\"mask\":\"ALL\",\"weight\":1,\"firstPersonWeight\":0.2,\"additive\":false,\"morphs\":true,\"objects\":true,\"overrideVr\":false,\"bones\":[],\"states\":[" + string.Join(",", sList) + "],\"transitions\":[" + string.Join(",", tList) + "]}";
        }

        private static string WheelItemJson(string id, string parent, string name, string kind, string target, string icon)
        {
            return "{\"id\":" + ExtractedMaterial.JsonStr(id) +
                   ",\"parent\":" + ExtractedMaterial.JsonStr(parent) +
                   ",\"name\":" + ExtractedMaterial.JsonStr(name) +
                   ",\"kind\":" + ExtractedMaterial.JsonStr(kind) +
                   ",\"target\":" + ExtractedMaterial.JsonStr(target) +
                   ",\"icon\":" + ExtractedMaterial.JsonStr(icon ?? "") + "}";
        }

        private static string ExtractControlParamName(object ctrl, string field)
        {
            object pObj = GetMember(ctrl, field);
            if (pObj == null) return "";
            return GetMember(pObj, "name") as string ?? "";
        }

        private static bool IsConstantCurve(AnimationCurve curve)
        {
            if (curve == null || curve.length <= 1) return true;
            var keys = curve.keys;
            float v0 = keys[0].value;
            for (int i = 1; i < keys.Length; i++)
            {
                if (Mathf.Abs(keys[i].value - v0) > 1e-5f) return false;
            }
            for (int i = 0; i < keys.Length; i++)
            {
                if (Mathf.Abs(keys[i].inTangent) > 1e-4f && !float.IsInfinity(keys[i].inTangent)) return false;
                if (Mathf.Abs(keys[i].outTangent) > 1e-4f && !float.IsInfinity(keys[i].outTangent)) return false;
            }
            return true;
        }

// Copyright © 2026 devdipe (AnyModel). All Rights Reserved — viewing and official use only.
// Unauthorized modification, redistribution, or forks are prohibited.
// AI/LLM-assisted editing, refactoring, or rewriting requires the author's written permission.
        private static void WriteEntry(ZipArchive zip, string name, byte[] data)
        {
            var level = (name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                         || name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                ? System.IO.Compression.CompressionLevel.NoCompression
                : System.IO.Compression.CompressionLevel.Fastest;
            var e = zip.CreateEntry(name, level);
            using (var s = e.Open()) s.Write(data, 0, data.Length);
        }

        private static string SanitizeMeshName(string raw) => string.IsNullOrWhiteSpace(raw) ? "Mesh" : (raw.Trim().Length > 64 ? raw.Trim().Substring(0, 64) : raw.Trim());

        private static string SanitizeParamName(string raw)
        {
            var sb = new StringBuilder(raw.Length);
            foreach (char c in raw)
            {
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '.')
                    sb.Append(c);
                else
                    sb.Append('_');
            }
            string s = sb.ToString();
            if (string.IsNullOrEmpty(s) || !((s[0] >= 'a' && s[0] <= 'z') || (s[0] >= 'A' && s[0] <= 'Z') || s[0] == '_'))
                s = "p_" + s;
            return s.Length > 58 ? s.Substring(0, 58) : s;
        }

        private static string MakeSafeId(string raw, int maxLen)
        {
            var sb = new StringBuilder(raw.Length);
            foreach (char c in raw)
            {
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
                    sb.Append(c);
                else
                    sb.Append('_');
            }
            string s = sb.ToString().Trim('_');
            if (string.IsNullOrEmpty(s)) s = "id";
            return s.Length > maxLen ? s.Substring(0, maxLen) : s;
        }

        private static string SafeLabel(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            // Strip Unity Rich Text tags like <b>, </b>, <color=#...>, <i>, <size=...>
            string s = System.Text.RegularExpressions.Regex.Replace(raw, "<[^>]+>", "").Trim();
            if (string.IsNullOrWhiteSpace(s)) return fallback;
            return s.Length > 96 ? s.Substring(0, 96) : s;
        }

        private static object GetMember(object obj, string name)
        {
            if (obj == null) return null;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var t = obj.GetType();
            var f = t.GetField(name, flags);
            if (f != null) return f.GetValue(obj);
            var p = t.GetProperty(name, flags);
            if (p != null && p.CanRead) return p.GetValue(obj);
            return null;
        }

        private static float GetFloatMember(object obj, string name, float def)
        {
            object v = GetMember(obj, name);
            if (v is float f) return f;
            if (v is double d) return (float)d;
            if (v is int i) return i;
            return def;
        }

        private static bool GetBoolMember(object obj, string name, bool def)
        {
            return GetMember(obj, name) is bool b ? b : def;
        }

        private static string Fmt(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "0" : v.ToString("0.####", CultureInfo.InvariantCulture);
    }
}
