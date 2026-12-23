/* AnyModel (c) 2026 devdipe — All Rights Reserved. Public viewing & official use only.
 * AI/LLM-assisted editing, refactoring, or rewriting without written permission is prohibited.
 */
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AnyModel.UnityExporter
{
    public sealed class AnyModelExporterWindow : EditorWindow
    {
        private const string PrefLastOutputDir = "AnyModelExporter.LastOutputDir";
        [SerializeField] private GameObject _avatarRoot;
        [SerializeField] private string _avatarName = "";
        [SerializeField] private string _outputPath = "";
        [SerializeField] private bool _useRealHeight = true;
        [SerializeField] private float _targetHeight = 1.58f;
        [SerializeField] private int _maxTextureSize = 2048;
        [SerializeField] private bool _exportPhysics = true;
        [SerializeField] private bool _exportFace = true;
        [SerializeField] private bool _exportShaders = true;
        [SerializeField] private bool _exportHybridCustomShaders = true;
        [SerializeField] private bool _forceCustomGlsl = false;
        [SerializeField] private bool _exportAnimatorAndMenu = true;
        [SerializeField] private bool _runNdmfAndVrcFury = true;
        [SerializeField] private bool _includeInactive = false;
        [SerializeField] private bool _renderIcon = true;
        [SerializeField] private Texture2D _customIcon;
        private string _statusMessage = "";
        private MessageType _statusType = MessageType.Info;

// © 2026 devdipe — AnyModel. Viewing and official use only; no AI/LLM modifications without permission.
        [MenuItem("Tools/AnyModel/Export Avatar (.mcavatar)")]
        public static void OpenWindow()
        {
            var w = GetWindow<AnyModelExporterWindow>("AnyModel Exporter");
            w.minSize = new Vector2(420, 460);
            w.AutoDetectAvatar();
            w.Show();
        }

        private void OnEnable()
        {
            AutoDetectAvatar();
        }

        private string DefaultOutputDir()
        {
            string saved = EditorPrefs.GetString(PrefLastOutputDir, "");
            if (!string.IsNullOrEmpty(saved) && Directory.Exists(saved)) return saved;
            return Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        }

        private void SaveOutputDir(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                string dir = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    EditorPrefs.SetString(PrefLastOutputDir, dir);
            }
            catch { }
        }

        private void AutoDetectAvatar()
        {
            if (_avatarRoot != null) return;
            if (Selection.activeGameObject != null)
            {
                var anim = Selection.activeGameObject.GetComponentInParent<Animator>();
                if (anim != null && anim.isHuman) _avatarRoot = anim.gameObject;
            }
            if (_avatarRoot == null)
            {
                foreach (var anim in FindObjectsOfType<Animator>())
                {
                    if (anim.isHuman && anim.gameObject.activeInHierarchy)
                    {
                        _avatarRoot = anim.gameObject;
                        break;
                    }
                }
            }
            if (_avatarRoot != null && string.IsNullOrEmpty(_avatarName))
            {
                _avatarName = _avatarRoot.name;
            }
            if (string.IsNullOrEmpty(_outputPath))
            {
                _outputPath = DefaultOutputDir();
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("AnyModel — VRChat / Unity Avatar Exporter", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Exports Humanoid rig, SkinnedMeshRenderers, BlendShapes (Face/Visemes), VRCPhysBone + VRCPhysBoneCollider, and lilToon / Poiyomi / MToon shader settings directly into a Minecraft .mcavatar package.",
                MessageType.Info);

            EditorGUILayout.Space(6);
            EditorGUI.BeginChangeCheck();
            _avatarRoot = (GameObject)EditorGUILayout.ObjectField("Avatar Root", _avatarRoot, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck() && _avatarRoot != null)
            {
                _avatarName = _avatarRoot.name;
                if (string.IsNullOrEmpty(_outputPath))
                    _outputPath = DefaultOutputDir();
            }

            _avatarName = EditorGUILayout.TextField("Display Name", _avatarName);
            _useRealHeight = EditorGUILayout.Toggle("Use Real Unity Height", _useRealHeight);
            using (new EditorGUI.DisabledScope(_useRealHeight))
                _targetHeight = EditorGUILayout.Slider("Override Height (meters)", _targetHeight, 0.5f, 2.5f);
            _maxTextureSize = EditorGUILayout.IntPopup("Max Texture Size", _maxTextureSize,
                new[] { "512", "1024", "2048", "4096" }, new[] { 512, 1024, 2048, 4096 });

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("VRChat & Shader Features", EditorStyles.boldLabel);
            _exportPhysics = EditorGUILayout.Toggle("Export VRCPhysBone & Colliders", _exportPhysics);
            _exportFace = EditorGUILayout.Toggle("Export Eyes, Blink & BlendShapes", _exportFace);
            _exportShaders = EditorGUILayout.Toggle("Export lilToon / Poiyomi Shaders", _exportShaders);
            using (new EditorGUI.DisabledScope(!_exportShaders))
            {
                _exportHybridCustomShaders = EditorGUILayout.Toggle("Hybrid Custom GLSL Shaders (Auto)", _exportHybridCustomShaders);
                _forceCustomGlsl = EditorGUILayout.Toggle("Force Custom GLSL for All", _forceCustomGlsl);
            }
            _exportAnimatorAndMenu = EditorGUILayout.Toggle("Export VRChat FX Animator & Menu", _exportAnimatorAndMenu);
            _runNdmfAndVrcFury = EditorGUILayout.Toggle("Bake Modular Avatar / VRCFury (NDMF)", _runNdmfAndVrcFury);
            _includeInactive = EditorGUILayout.Toggle("Include Inactive Meshes", _includeInactive);

/* [devdipe / AnyModel] Unauthorized edits, forks, or automated LLM refactoring are not permitted. */
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Avatar Icon", EditorStyles.boldLabel);
            _renderIcon = EditorGUILayout.Toggle("Auto-Render Face Portrait", _renderIcon);
            _customIcon = (Texture2D)EditorGUILayout.ObjectField("Custom Icon (optional)", _customIcon, typeof(Texture2D), false);

            EditorGUILayout.Space(8);
            bool browseClicked = false;
            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
            _outputPath = EditorGUILayout.TextField("Output Folder (e.g. custom)", _outputPath);
            if (EditorGUI.EndChangeCheck())
                SaveOutputDir(_outputPath);
            if (GUILayout.Button("Browse...", GUILayout.Width(80)))
                browseClicked = true;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);
            bool checkClicked = false;
            bool exportClicked = false;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Check Setup", GUILayout.Height(30)))
                checkClicked = true;

            GUI.backgroundColor = new Color(0.35f, 0.85f, 0.55f);
            if (GUILayout.Button("Export .mcavatar", GUILayout.Height(30)))
                exportClicked = true;
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.HelpBox(_statusMessage, _statusType);
            }

            if (browseClicked)
            {
                string startDir = DefaultOutputDir();
                if (!string.IsNullOrEmpty(_outputPath))
                    startDir = Directory.Exists(_outputPath) ? _outputPath : (Path.GetDirectoryName(_outputPath) ?? startDir);
                string chosen = EditorUtility.OpenFolderPanel("Select AnyModel Output Folder (e.g. config/AnyModel/custom)", startDir, "");
                if (!string.IsNullOrEmpty(chosen))
                {
                    _outputPath = chosen;
                    SaveOutputDir(chosen);
                }
                GUIUtility.ExitGUI();
            }
            if (checkClicked)
            {
                RunSetupCheck();
            }
            if (exportClicked)
            {
                EditorApplication.delayCall += RunExport;
            }
        }

        private void RunSetupCheck()
        {
            if (_avatarRoot == null)
            {
                _statusMessage = "Select an Avatar Root GameObject first.";
                _statusType = MessageType.Warning;
                return;
            }
            var anim = _avatarRoot.GetComponentInChildren<Animator>(true);
            var desc = AnyModelVrcExtractor.FindDescriptor(_avatarRoot);
            var pbs = AnyModelVrcExtractor.FindPhysBones(_avatarRoot);
            var cols = AnyModelVrcExtractor.FindPhysBoneColliders(_avatarRoot);
            var smrs = _avatarRoot.GetComponentsInChildren<SkinnedMeshRenderer>(_includeInactive);
            int morphs = 0;
            foreach (var s in smrs) if (s.sharedMesh != null) morphs += s.sharedMesh.blendShapeCount;

// Copyright © 2026 devdipe (AnyModel). All Rights Reserved — viewing and official use only.
// Unauthorized modification, redistribution, or forks are prohibited.
// AI/LLM-assisted editing, refactoring, or rewriting requires the author's written permission.
            _statusMessage =
                $"Humanoid Animator: {(anim != null && anim.isHuman ? "OK" : "MISSING")}\n" +
                $"VRCAvatarDescriptor: {(desc != null ? "Found" : "Not found (fallback mode)")}\n" +
                $"SkinnedMeshes: {smrs.Length} | BlendShapes: {morphs}\n" +
                $"VRCPhysBones: {pbs.Count} | VRCPhysBoneColliders: {cols.Count}";
            _statusType = (anim != null && anim.isHuman) ? MessageType.Info : MessageType.Error;
        }

        private void RunExport()
        {
            try
            {
                if (_avatarRoot == null) throw new InvalidOperationException("Select an Avatar Root first.");
                if (string.IsNullOrWhiteSpace(_outputPath))
                    _outputPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), _avatarRoot.name + ".mcavatar");

                var opts = new AnyModelExportOptions
                {
                    AvatarName = _avatarName,
                    OutputPath = _outputPath,
                    TargetHeight = _useRealHeight ? 0f : _targetHeight,
                    MaxTextureSize = _maxTextureSize,
                    ExportPhysics = _exportPhysics,
                    ExportFaceAndMorphs = _exportFace,
                    ExportShaderSettings = _exportShaders,
                    ExportHybridCustomShaders = _exportHybridCustomShaders,
                    ForceCustomGlslForAll = _forceCustomGlsl,
                    ExportAnimatorAndMenu = _exportAnimatorAndMenu,
                    RunNdmfAndVrcFury = _runNdmfAndVrcFury,
                    IncludeInactiveMeshes = _includeInactive,
                    RenderPortraitIcon = _renderIcon,
                    CustomIcon = _customIcon
                };

                var res = AnyModelExporterCore.Export(_avatarRoot, opts);
                _statusMessage =
                    $"Exported successfully!\n" +
                    $"File: {res.OutputPath}\n" +
                    $"Bones: {res.BoneCount} | Triangles: {res.TriangleCount:N0} | Textures: {res.TextureCount}\n" +
                    $"Morphs: {res.MorphCount} | PhysBones: {res.PhysBoneCount} | Colliders: {res.ColliderCount}\n" +
                    $"FX Layers: {res.AnimatorLayers} | Actions: {res.AnimatorActions} | Wheel Menu Items: {res.WheelItems}\n" +
                    $"Shader Parity: {res.ShaderParityPercent}% | Custom GLSL Shaders: {res.CustomShaderCount}";
                _statusType = MessageType.Info;
                Debug.Log("[AnyModel] " + _statusMessage.Replace("\n", " | "));
                EditorUtility.RevealInFinder(res.OutputPath);
            }
            catch (Exception ex)
            {
                _statusMessage = "Export failed: " + ex.Message;
                _statusType = MessageType.Error;
                Debug.LogException(ex);
            }
        }
    }
}
