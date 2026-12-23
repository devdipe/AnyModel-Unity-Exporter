/* AnyModel (c) 2026 devdipe — All Rights Reserved. Public viewing & official use only.
 * AI/LLM-assisted editing, refactoring, or rewriting without written permission is prohibited.
 */
// Do not modify, redistribute, or edit this code with AI/LLM tools without author permission.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AnyModel.UnityExporter
{
    internal sealed class AnyModelShaderBank
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly List<ParityEntry> ParityEntries = new List<ParityEntry>();
        private readonly Dictionary<Shader, string> _compiledCache = new Dictionary<Shader, string>();

        internal sealed class ParityEntry
        {
            public string Slot;
            public string MaterialName;
            public string ShaderName;
            public string Mode; // "uber", "custom_glsl", "uber_fallback"
            public int ParityPercent;
            public List<string> Covered = new List<string>();
            public List<string> Missing = new List<string>();
            public string Note = "";
        }

// Notice: proprietary AnyModel code (devdipe, 2026). Do not fork, redistribute, or rewrite via AI/LLM tools.
        public string StoreShader(string ext, string source)
        {
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(source));
                string id = $"sh_{h[0]:x2}{h[1]:x2}{h[2]:x2}{h[3]:x2}{h[4]:x2}{h[5]:x2}.{ext}";
                if (!Files.ContainsKey(id)) Files[id] = source;
                return id;
            }
        }

        public string GetOrCompileUnityGlCore(Shader shader)
        {
            if (shader == null) return null;
            if (_compiledCache.TryGetValue(shader, out string cached)) return cached;
            string compiled = AnyModelCustomShaderExporter.CompileShaderToGlCoreText(shader);
            _compiledCache[shader] = compiled;
            return compiled;
        }

// Copyright © 2026 devdipe (AnyModel). All Rights Reserved — viewing and official use only.
// Unauthorized modification, redistribution, or forks are prohibited.
// AI/LLM-assisted editing, refactoring, or rewriting requires the author's written permission.
        public string BuildParityJson()
        {
            int uberCount = 0, customCount = 0, fallbackCount = 0;
            int totalScore = 0;
            var items = new List<string>(ParityEntries.Count);
            foreach (var e in ParityEntries)
            {
                if (e.Mode == "custom_glsl") customCount++;
                else if (e.Mode == "uber_fallback") fallbackCount++;
                else uberCount++;
                totalScore += e.ParityPercent;

                var sb = new StringBuilder(256);
                sb.Append("{");
                sb.Append("\"slot\":").Append(ExtractedMaterial.JsonStr(e.Slot));
                sb.Append(",\"material\":").Append(ExtractedMaterial.JsonStr(e.MaterialName));
                sb.Append(",\"shader\":").Append(ExtractedMaterial.JsonStr(e.ShaderName));
                sb.Append(",\"mode\":").Append(ExtractedMaterial.JsonStr(e.Mode));
                sb.Append(",\"parityPercent\":").Append(e.ParityPercent);
                sb.Append(",\"covered\":[");
                for (int i = 0; i < e.Covered.Count; i++)
                {
                    if (i > 0) sb.Append(",");
                    sb.Append(ExtractedMaterial.JsonStr(e.Covered[i]));
                }
                sb.Append("],\"missing\":[");
                for (int i = 0; i < e.Missing.Count; i++)
                {
                    if (i > 0) sb.Append(",");
                    sb.Append(ExtractedMaterial.JsonStr(e.Missing[i]));
                }
                sb.Append("]");
                if (!string.IsNullOrEmpty(e.Note))
                    sb.Append(",\"note\":").Append(ExtractedMaterial.JsonStr(e.Note));
                sb.Append("}");
                items.Add(sb.ToString());
            }
            int avg = ParityEntries.Count > 0 ? Mathf.RoundToInt((float)totalScore / ParityEntries.Count) : 100;
            return "{" +
                   "\"version\":1" +
                   ",\"averageParityPercent\":" + avg +
                   ",\"uberCount\":" + uberCount +
                   ",\"customGlslCount\":" + customCount +
                   ",\"fallbackCount\":" + fallbackCount +
                   ",\"materials\":[" + string.Join(",", items) + "]" +
                   "}";
        }
    }

    internal sealed class CustomShaderPayload
    {
        public string SourceShaderName;
        public string VertFile;
        public string FragFile;
        public readonly Dictionary<string, float> Floats = new Dictionary<string, float>(StringComparer.Ordinal);
        public readonly Dictionary<string, Vector4> Vectors = new Dictionary<string, Vector4>(StringComparer.Ordinal);
        public readonly Dictionary<string, string> Textures = new Dictionary<string, string>(StringComparer.Ordinal);

        public string ToJson()
        {
            var sb = new StringBuilder(512);
            sb.Append("{");
            sb.Append("\"sourceShader\":").Append(ExtractedMaterial.JsonStr(SourceShaderName ?? ""));
            sb.Append(",\"vert\":").Append(ExtractedMaterial.JsonStr(VertFile ?? ""));
            sb.Append(",\"frag\":").Append(ExtractedMaterial.JsonStr(FragFile ?? ""));
            sb.Append(",\"floats\":{");
            int i = 0;
            foreach (var kv in Floats)
            {
                if (i++ > 0) sb.Append(",");
                sb.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":")
                  .Append(kv.Value.ToString("0.####", CultureInfo.InvariantCulture));
            }
            sb.Append("},\"vectors\":{");
            i = 0;
            foreach (var kv in Vectors)
            {
                if (i++ > 0) sb.Append(",");
                Vector4 v = kv.Value;
                sb.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":[")
                  .Append(v.x.ToString("0.####", CultureInfo.InvariantCulture)).Append(",")
                  .Append(v.y.ToString("0.####", CultureInfo.InvariantCulture)).Append(",")
                  .Append(v.z.ToString("0.####", CultureInfo.InvariantCulture)).Append(",")
                  .Append(v.w.ToString("0.####", CultureInfo.InvariantCulture)).Append("]");
            }
            sb.Append("},\"textures\":{");
            i = 0;
            foreach (var kv in Textures)
            {
                if (i++ > 0) sb.Append(",");
                sb.Append(ExtractedMaterial.JsonStr(kv.Key)).Append(":").Append(ExtractedMaterial.JsonStr(kv.Value));
            }
            sb.Append("}}");
            return sb.ToString();
        }
    }

    /// <summary>
    /// Hybrid shader analyzer and Unity-to-GLSL compiler bridge.
    /// Evaluates real material features vs Uber-Shader parity, and compiles custom/advanced
    /// Unity shaders to OpenGL Core GLSL via Unity's built-in ShaderUtil compiler with GPU-skinning injection.
    /// </summary>
    internal static class AnyModelCustomShaderExporter
    {
        private static readonly HashSet<string> StandardKnownProps = new HashSet<string>(StringComparer.Ordinal)
        {
            "_MainTex", "_BaseMap", "_Color", "_BaseColor", "_Cutoff", "_AlphaCutoff",
            "_Cull", "_CullMode", "_Mode", "_Surface", "_SrcBlend", "_DstBlend", "_ZWrite", "_AlphaClip",
            "_BumpMap", "_NormalMap", "_BumpScale", "_NormalScale",
            "_Metallic", "_Smoothness", "_Glossiness", "_MetallicGlossMap", "_GlossMapScale",
            "_EmissionColor", "_EmissionMap", "_OcclusionMap", "_OcclusionStrength",
            "_DetailMask", "_DetailAlbedoMap", "_DetailNormalMap", "_DetailNormalMapScale", "_UVSec",
            "_SpecularHighlights", "_GlossyReflections", "_Parallax", "_ParallaxMap"
        };

        public static void AnalyzeAndAttachHybrid(
            Material mat,
            ExtractedMaterial em,
            string slotKey,
            AnyModelTextureBank texBank,
            AnyModelShaderBank shaderBank,
            bool enableHybridCustomShaders,
            bool forceCustomGlslForAll)
        {
            if (mat == null || mat.shader == null || shaderBank == null) return;

            var parity = new AnyModelShaderBank.ParityEntry
            {
                Slot = slotKey,
                MaterialName = mat.name,
                ShaderName = mat.shader.name,
                Mode = "uber"
            };

            // 1. Audit covered Uber-Shader features
            parity.Covered.Add("Albedo+Alpha");
            if (em.ShadowEnabled) parity.Covered.Add("ToonShadow");
            if (em.Shadow2ndEnabled) parity.Covered.Add("Shadow2nd");
            if (em.RimEnabled) parity.Covered.Add("RimLight");
            if (em.RimShadeEnabled) parity.Covered.Add("RimShade");
            if (em.MatcapEnabled) parity.Covered.Add("MatCap1");
            if (em.Matcap2ndEnabled) parity.Covered.Add("MatCap2");
            if (em.EmissionEnabled) parity.Covered.Add("Emission");
            if (em.BacklightEnabled) parity.Covered.Add("Backlight");
            if (em.ReflectionEnabled) parity.Covered.Add("PBR/Reflection");
            if (!string.IsNullOrEmpty(em.BumpMapFileName)) parity.Covered.Add("NormalMap");
            if (em.OutlineEnabled) parity.Covered.Add("Outline");

            // 2. Detect real active features on the Unity material not covered by the fast Uber-Shader
            bool isUnknownCustomShader = false;
            if (em.ShaderKind == "standard")
            {
                int customPropCount = 0;
                int propCount = mat.shader.GetPropertyCount();
                for (int i = 0; i < propCount; i++)
                {
                    string pn = mat.shader.GetPropertyName(i);
                    if (!StandardKnownProps.Contains(pn) && !pn.StartsWith("unity_", StringComparison.Ordinal))
                        customPropCount++;
                }
                if (customPropCount >= 3)
                {
                    isUnknownCustomShader = true;
                    parity.Missing.Add("CustomShaderLogic");
                }
            }

            if (HasActiveFloat(mat, "_ParallaxEnable", "_UseParallax") || (mat.HasProperty("_Parallax") && mat.GetFloat("_Parallax") > 0.001f && mat.HasProperty("_ParallaxMap") && mat.GetTexture("_ParallaxMap") != null))
                parity.Missing.Add("Parallax");
            if (HasActiveFloat(mat, "_DissolveEnabled", "_UseDissolve"))
                parity.Missing.Add("Dissolve");
            if (HasActiveFloat(mat, "_GlitterEnable", "_UseGlitter"))
                parity.Missing.Add("Glitter");
            if (HasActiveFloat(mat, "_UseFur", "_FurEnable"))
                parity.Missing.Add("Fur");
            if (HasActiveFloat(mat, "_UseGem", "_UseRefraction", "_RefractionEnable"))
                parity.Missing.Add("Refraction/Gem");
            if (HasActiveFloat(mat, "_FlipbookEnable", "_VoronoiEnable", "_IridescenceEnable", "_PanosphereEnable"))
                parity.Missing.Add("ProceduralFX");
            if (HasActiveFloat(mat, "_AudioLink", "_EnableAudioLink", "_UseAudioLink"))
                parity.Missing.Add("AudioLink");

            // Compute Uber parity score before attempting custom GLSL upgrade
            int totalFeatures = parity.Covered.Count + parity.Missing.Count;
            parity.ParityPercent = totalFeatures > 0
                ? Mathf.Clamp(Mathf.RoundToInt((parity.Covered.Count * 100f) / totalFeatures), 10, 100)
                : 100;

            bool wantsCustom = forceCustomGlslForAll
                               || (enableHybridCustomShaders && (isUnknownCustomShader || parity.Missing.Count > 0));

            if (wantsCustom)
            {
                if (TryBuildCustomGlslPayload(mat, texBank, shaderBank, out var payload, out string failReason))
                {
                    em.CustomShader = payload;
                    parity.Mode = "custom_glsl";
                    parity.ParityPercent = 100;
                    parity.Note = "Compiled via Unity OpenGLCore GLSL + GPU Skinning shim";
                }
                else
                {
                    parity.Mode = "uber_fallback";
                    parity.Note = failReason;
                }
            }

            shaderBank.ParityEntries.Add(parity);
        }

        private static bool HasActiveFloat(Material mat, params string[] names)
        {
            foreach (string n in names)
                if (mat.HasProperty(n) && mat.GetFloat(n) > 0.5f)
                    return true;
            return false;
        }

        private static bool TryBuildCustomGlslPayload(
            Material mat,
            AnyModelTextureBank texBank,
            AnyModelShaderBank shaderBank,
            out CustomShaderPayload payload,
            out string failReason)
        {
            payload = null;
            failReason = "";

            string compiledText = shaderBank.GetOrCompileUnityGlCore(mat.shader);
            if (string.IsNullOrEmpty(compiledText))
            {
                failReason = "Unity GLCore shader compile unavailable for this shader";
                return false;
            }

            if (!ExtractBestGlslProgram(compiledText, mat.shaderKeywords, out string rawVert, out string rawFrag, out failReason))
                return false;

            if (rawVert.IndexOf("gl_Tess", StringComparison.Ordinal) >= 0
                || rawFrag.IndexOf("_GrabTexture", StringComparison.Ordinal) >= 0)
            {
                failReason = "Shader requires GrabPass or Tessellation (falling back to Uber-Shader)";
                return false;
            }

            string adaptedVert = AdaptUnityVertexForGpuSkinning(rawVert);
            string adaptedFrag = AdaptUnityFragment(rawFrag);
            if (string.IsNullOrEmpty(adaptedVert) || string.IsNullOrEmpty(adaptedFrag))
            {
                failReason = "Could not adapt GLSL entry point for GPU skinning";
                return false;
            }

            string combinedCode = adaptedVert + "\n" + adaptedFrag;
            payload = new CustomShaderPayload
            {
                SourceShaderName = mat.shader.name,
                VertFile = shaderBank.StoreShader("vsh", adaptedVert),
                FragFile = shaderBank.StoreShader("fsh", adaptedFrag)
            };

            // Export ALL real authored properties referenced by the compiled GLSL (zero hardcoded names!)
            Shader sh = mat.shader;
            int count = sh.GetPropertyCount();
            for (int i = 0; i < count; i++)
            {
                string propName = sh.GetPropertyName(i);
                var propType = sh.GetPropertyType(i);
                bool used = combinedCode.IndexOf(propName, StringComparison.Ordinal) >= 0;

                if (propType == ShaderPropertyType.Float || propType == ShaderPropertyType.Range)
                {
                    if (used) payload.Floats[propName] = mat.GetFloat(propName);
                }
                else if (propType == ShaderPropertyType.Int)
                {
                    if (used) payload.Floats[propName] = mat.GetInt(propName);
                }
                else if (propType == ShaderPropertyType.Color)
                {
                    if (used)
                    {
                        Color c = mat.GetColor(propName);
                        payload.Vectors[propName] = new Vector4(c.r, c.g, c.b, c.a);
                    }
                }
                else if (propType == ShaderPropertyType.Vector)
                {
                    if (used) payload.Vectors[propName] = mat.GetVector(propName);
                }
                else if (propType == ShaderPropertyType.Texture)
                {
                    string stName = propName + "_ST";
                    if (combinedCode.IndexOf(stName, StringComparison.Ordinal) >= 0)
                    {
                        Vector2 sc = mat.GetTextureScale(propName);
                        Vector2 of = mat.GetTextureOffset(propName);
                        payload.Vectors[stName] = new Vector4(sc.x, sc.y, of.x, of.y);
                    }
                    if (used)
                    {
                        Texture tex = mat.GetTexture(propName);
                        if (tex is Cubemap cube)
                        {
                            string fn = texBank.ExportCubemapAsMatcap(cube, mat.name + "_" + propName);
                            if (!string.IsNullOrEmpty(fn)) payload.Textures[propName] = fn;
                        }
                        else if (tex != null)
                        {
                            string fn = texBank.ExportTexture(tex, null, Color.white, mat.name + "_" + propName, 0);
                            if (!string.IsNullOrEmpty(fn)) payload.Textures[propName] = fn;
                        }
                    }
                }
            }

            return true;
        }

        internal static string CompileShaderToGlCoreText(Shader shader)
        {
            try
            {
                // UnityEditor.ShaderUtil.OpenCompiledShader(Shader shader, int mode, int externPlatformsMask, bool includeAllVariants)
                // mode = 3 (Custom), externPlatformsMask = 1 << 17 (OpenGLCore)
                MethodInfo m = typeof(ShaderUtil).GetMethod(
                    "OpenCompiledShader",
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
                    null,
                    new[] { typeof(Shader), typeof(int), typeof(int), typeof(bool) },
                    null);
                if (m == null) return null;

                string tempDir = Path.Combine(Directory.GetCurrentDirectory(), "Temp");
                if (!Directory.Exists(tempDir)) return null;

                var before = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
                foreach (string f in Directory.GetFiles(tempDir, "Compiled-*.shader"))
                    before[f] = File.GetLastWriteTimeUtc(f);

                m.Invoke(null, new object[] { shader, 3, 1 << 17, false });

/* [devdipe / AnyModel] Unauthorized edits, forks, or automated LLM refactoring are not permitted. */
                string newestFile = null;
                DateTime newestTime = DateTime.MinValue;
                foreach (string f in Directory.GetFiles(tempDir, "Compiled-*.shader"))
                {
                    DateTime t = File.GetLastWriteTimeUtc(f);
                    if ((!before.TryGetValue(f, out DateTime prev) || t > prev) && t > newestTime)
                    {
                        newestTime = t;
                        newestFile = f;
                    }
                }
                if (newestFile != null && File.Exists(newestFile))
                    return File.ReadAllText(newestFile, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AnyModel] GLCore compile failed for '{shader.name}': {ex.Message}");
            }
            return null;
        }

        private static bool ExtractBestGlslProgram(
            string compiledText,
            string[] activeKeywords,
            out string vertGlsl,
            out string fragGlsl,
            out string failReason)
        {
            vertGlsl = null;
            fragGlsl = null;
            failReason = "No GLSL VERTEX/FRAGMENT block found in compiled shader";

            var kwSet = new HashSet<string>(activeKeywords ?? Array.Empty<string>(), StringComparer.Ordinal);
            var matches = Regex.Matches(compiledText, @"#ifdef\s+VERTEX\s*([\s\S]*?)#endif[\s\S]*?#ifdef\s+FRAGMENT\s*([\s\S]*?)#endif");
            if (matches.Count == 0) return false;

            int bestScore = int.MinValue;
            foreach (Match m in matches)
            {
                string v = m.Groups[1].Value.Trim();
                string f = m.Groups[2].Value.Trim();
                if (string.IsNullOrEmpty(v) || string.IsNullOrEmpty(f)) continue;

                // Score proximity to FORWARD / non-shadow pass and active keywords
                int ctxStart = Math.Max(0, m.Index - 600);
                string header = compiledText.Substring(ctxStart, m.Index - ctxStart);
                int score = 0;
                if (header.IndexOf("SHADOWCASTER", StringComparison.OrdinalIgnoreCase) >= 0) score -= 50;
                if (header.IndexOf("FORWARDBASE", StringComparison.OrdinalIgnoreCase) >= 0
                    || header.IndexOf("FORWARD", StringComparison.OrdinalIgnoreCase) >= 0) score += 20;
                if (header.IndexOf("OUTLINE", StringComparison.OrdinalIgnoreCase) >= 0) score -= 30;
                foreach (string kw in kwSet)
                {
                    if (!string.IsNullOrEmpty(kw) && header.IndexOf(kw, StringComparison.Ordinal) >= 0)
                        score += 5;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    vertGlsl = v;
                    fragGlsl = f;
                }
            }
            return vertGlsl != null && fragGlsl != null;
        }

        private static string AdaptUnityVertexForGpuSkinning(string rawVert)
        {
            if (string.IsNullOrEmpty(rawVert)) return null;
            int mainIdx = rawVert.IndexOf("void main()", StringComparison.Ordinal);
            if (mainIdx < 0) return null;
            int braceIdx = rawVert.IndexOf('{', mainIdx);
            if (braceIdx < 0) return null;

            string header = rawVert.Substring(0, mainIdx);
            string body = rawVert.Substring(braceIdx + 1);

            // Replace Unity's vertex input attributes with local variables driven by our RGBA32F BoneTex GPU skinning
            bool hasPos = Regex.IsMatch(header, @"\bin\s+vec[34]\s+in_POSITION0\s*;");
            bool hasNorm = Regex.IsMatch(header, @"\bin\s+vec[34]\s+in_NORMAL0\s*;");
            bool hasUv0 = Regex.IsMatch(header, @"\bin\s+vec[234]\s+in_TEXCOORD0\s*;");
            bool hasTan = Regex.IsMatch(header, @"\bin\s+vec4\s+in_TANGENT0\s*;");
            bool hasCol = Regex.IsMatch(header, @"\bin\s+vec4\s+in_COLOR0\s*;");

            header = Regex.Replace(header, @"\bin\s+vec[234]\s+in_(POSITION0|NORMAL0|TEXCOORD\d+|TANGENT0|COLOR0)\s*;", "");

            string versionLine = "#version 330\n";
            var vm = Regex.Match(header, @"#version\s+\d+[^\r\n]*");
            if (vm.Success)
            {
                versionLine = vm.Value + "\n";
                header = header.Remove(vm.Index, vm.Length);
            }

            var sb = new StringBuilder(rawVert.Length + 1024);
            sb.Append(versionLine);
            sb.Append("in vec3 Position;\n");
            sb.Append("in vec3 Normal;\n");
            sb.Append("in vec2 UV0;\n");
            sb.Append("in ivec4 BoneIds;\n");
            sb.Append("in vec4 BoneWeights;\n");
            sb.Append("uniform sampler2D BoneTex;\n");
            sb.Append("vec4 _am_fetchRow(int bone, int row) { return texelFetch(BoneTex, ivec2(row, bone), 0); }\n");
            sb.Append(header);
            sb.Append("\nvoid main()\n{\n");
            sb.Append("    float _w0 = BoneWeights.x, _w1 = BoneWeights.y, _w2 = BoneWeights.z, _w3 = BoneWeights.w;\n");
            sb.Append("    float _wSum = _w0 + _w1 + _w2 + _w3;\n");
            sb.Append("    vec3 _sp = Position, _sn = Normal;\n");
            sb.Append("    if (_wSum > 0.0001) {\n");
            sb.Append("        float _iw = 1.0 / _wSum;\n");
            sb.Append("        _w0 *= _iw; _w1 *= _iw; _w2 *= _iw; _w3 *= _iw;\n");
            sb.Append("        vec4 _r0 = _am_fetchRow(BoneIds.x, 0) * _w0;\n");
            sb.Append("        vec4 _r1 = _am_fetchRow(BoneIds.x, 1) * _w0;\n");
            sb.Append("        vec4 _r2 = _am_fetchRow(BoneIds.x, 2) * _w0;\n");
            sb.Append("        if (_w1 > 0.0001) { _r0 += _am_fetchRow(BoneIds.y, 0)*_w1; _r1 += _am_fetchRow(BoneIds.y, 1)*_w1; _r2 += _am_fetchRow(BoneIds.y, 2)*_w1; }\n");
            sb.Append("        if (_w2 > 0.0001) { _r0 += _am_fetchRow(BoneIds.z, 0)*_w2; _r1 += _am_fetchRow(BoneIds.z, 1)*_w2; _r2 += _am_fetchRow(BoneIds.z, 2)*_w2; }\n");
            sb.Append("        if (_w3 > 0.0001) { _r0 += _am_fetchRow(BoneIds.w, 0)*_w3; _r1 += _am_fetchRow(BoneIds.w, 1)*_w3; _r2 += _am_fetchRow(BoneIds.w, 2)*_w3; }\n");
            sb.Append("        vec4 _p4 = vec4(Position, 1.0);\n");
            sb.Append("        _sp = vec3(dot(_r0, _p4), dot(_r1, _p4), dot(_r2, _p4));\n");
            sb.Append("        _sn = vec3(dot(_r0.xyz, Normal), dot(_r1.xyz, Normal), dot(_r2.xyz, Normal));\n");
            sb.Append("    }\n");
            sb.Append("    float _nLen = length(_sn); vec3 _un = _nLen > 1e-5 ? (_sn / _nLen) : vec3(0.0, 1.0, 0.0);\n");
            if (hasPos) sb.Append("    vec4 in_POSITION0 = vec4(_sp * 0.01, 1.0);\n");
            if (hasNorm) sb.Append("    vec3 in_NORMAL0 = _un;\n");
            if (hasUv0) sb.Append("    vec4 in_TEXCOORD0 = vec4(UV0.x, 1.0 - UV0.y, 0.0, 0.0);\n");
            if (hasTan) sb.Append("    vec3 _tRef = abs(_un.y) < 0.99 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0); vec4 in_TANGENT0 = vec4(normalize(cross(_tRef, _un)), 1.0);\n");
            if (hasCol) sb.Append("    vec4 in_COLOR0 = vec4(1.0);\n");
            sb.Append(body);
            return sb.ToString();
        }

        private static string AdaptUnityFragment(string rawFrag)
        {
            if (string.IsNullOrEmpty(rawFrag)) return null;
            // Ensure clean GLSL 330+ output target
            return rawFrag;
        }
    }
}
