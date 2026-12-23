// © 2026 devdipe — AnyModel. Viewing and official use only; no AI/LLM modifications without permission.
// Do not modify, redistribute, or edit this code with AI/LLM tools without author permission.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/* [devdipe / AnyModel] Unauthorized edits, forks, or automated LLM refactoring are not permitted. */
namespace AnyModel.UnityExporter
{
    internal sealed class ExtractedMaterial
    {
        public string AlbedoFileName;
        public bool IncludeAlbedoInJson;
        public string ShaderKind = "toon";
        public Color BaseColor = Color.white;
        public float Cutoff = 0.1f;
        public int Cull = 0; // 0=Off, 1=Front, 2=Back
        public string Blend = "cutout"; // opaque, cutout, transparent

        public bool ShadowEnabled;
        public Color ShadowColor = new Color(0.78f, 0.74f, 0.82f, 1f);
        public float ShadowBorder = 0.45f;
        public float ShadowBlur = 0.12f;
        public float ShadowStrength = 0.55f;
        public string ShadowColorTexFileName = "";

        public bool Shadow2ndEnabled;
        public Color Shadow2ndColor = new Color(0.58f, 0.52f, 0.65f, 1f);
        public float Shadow2ndBorder = 0.25f;
        public float Shadow2ndBlur = 0.15f;
        public float Shadow2ndStrength = 0.45f;

        public bool RimEnabled;
        public Color RimColor = Color.white;
        public float RimBorder = 0.55f;
        public float RimBlur = 0.25f;
        public float RimPower = 3.0f;
        public float RimStrength = 0.5f;
        public int RimBlendMode = 0; // 0=Add, 1=Mul, 2=Screen, 3=Alpha
        public float RimShadowMask = 0f;
        public float RimMainStrength = 0f;
        public float RimEnableLighting = 1f;
        public float RimDirStrength = 0f;
        public float RimDirRange = 0f;
        public float RimIndirRange = 0f;
        public float RimIndirBorder = 0.5f;
        public float RimIndirBlur = 0.1f;
        public Color RimIndirColor = Color.white;

        public bool RimShadeEnabled;
        public Color RimShadeColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        public float RimShadeBorder = 0.5f;
        public float RimShadeBlur = 1.0f;
        public float RimShadePower = 1.0f;
        public float RimShadeStrength = 0.5f;

        public bool MatcapEnabled;
        public string MatcapFileName = "";
        public string MatcapMaskFileName = "";
        public Color MatcapColor = Color.white;
        public float MatcapStrength = 0.5f;
        public int MatcapMode = 0; // 0=Add, 1=Mul, 2=Screen, 3=Alpha
        public float MatcapMainStrength = 0f;
        public float MatcapShadowMask = 0f;
        public float MatcapEnableLighting = 1f;
        public float MatcapNormalStrength = 1f;
        public Vector4 MatcapST = new Vector4(1f, 1f, 0f, 0f);
        public string MatcapBumpMapFileName = "";
        public float MatcapBumpScale = 0f;

        public bool Matcap2ndEnabled;
        public string Matcap2ndFileName = "";
        public string Matcap2ndMaskFileName = "";
        public Color Matcap2ndColor = Color.white;
        public float Matcap2ndStrength = 0.5f;
        public int Matcap2ndMode = 0; // 0=Add, 1=Mul, 2=Screen, 3=Alpha
        public float Matcap2ndMainStrength = 0f;
        public float Matcap2ndShadowMask = 0f;
        public float Matcap2ndEnableLighting = 1f;
        public float Matcap2ndNormalStrength = 1f;
        public Vector4 Matcap2ndST = new Vector4(1f, 1f, 0f, 0f);

// Notice: proprietary AnyModel code (devdipe, 2026). Do not fork, redistribute, or rewrite via AI/LLM tools.
        public bool EmissionEnabled;
        public string EmissionFileName = "";
        public Color EmissionColor = Color.white;
        public float EmissionStrength = 1.0f;
        public float EmissionMainStrength, EmissionOpacity = 1f;
        public int EmissionBlendMode = 1;
        public bool EmissionLinear;

        public bool BacklightEnabled;
        public Color BacklightColor = new Color(1f, 0.96f, 0.92f, 1f);
        public float BacklightBorder = 0.35f;
        public float BacklightBlur = 0.35f;
        public float BacklightStrength = 0.35f;
        public float BacklightMainStrength = 0f;

        public bool HasBackfaceColor;
        public Color BackfaceColor = Color.white;

        public bool ReflectionEnabled;
        public bool ApplyReflection = true;
        public bool ApplySpecular = true;
        public float Metallic = 0f;
        public float Smoothness = 0.5f;
        public float Reflectance = 0.04f;
        public int ReflectionBlendMode = 0; // 0=Add, 1=Mul, 2=Screen, 3=Normal
        public bool SpecularToon = false;
        public float SpecularBorder = 0.5f;
        public float SpecularBlur = 0f;
        public bool AnisoEnabled = false;
        public float AnisoScale = 1f;
        public float AnisoTangentWidth = 1f;
        public float AnisoBitangentWidth = 1f;
        public float AnisoSpecularStrength = 1f;
        public float AnisoShift = 0f;
        public float ShadowNormalStrength = 1f;
        public float Shadow2ndNormalStrength = 1f;
        public Color ReflectionColor = Color.white;
        public string ReflectionColorTexFileName = "";
        public Vector4 ReflectionTexST = new Vector4(1f, 1f, 0f, 0f);
        public bool ReflectionCubeOverride = false;
        public Color ReflectionCubeColor = Color.white;
        public float ReflectionCubeEnableLighting = 1f;
        public string ReflectionCubeTexFileName = "";
        public float ReflectionNormalStrength = 1f;
        public float SpecularNormalStrength = 1f;
        public float GsaaStrength = 0f;
        public string PackedMaskFileName = "";

        public float AsUnlit = 0f;
        public float LightMinLimit = 0.05f;

        public string BumpMapFileName = "";
        public float BumpScale = 1.0f;
        public Vector4 BumpMapST = new Vector4(1f, 1f, 0f, 0f);
        public Vector4 MatcapBumpMapST = new Vector4(1f, 1f, 0f, 0f);

        public bool OutlineEnabled = false;
        public Color OutlineColor = Color.black;
        public float OutlineWidth = 1.0f;
        public float OutlineFixWidth = 0.5f;
        public string OutlineWidthMaskFileName = "";

        public bool MatcapApplyTransparency = true;
        public bool Matcap2ndApplyTransparency = true;
        public bool RimApplyTransparency = true;
        public bool ReflectionApplyTransparency = true;

        public string DissolveMaskFileName = "";
        public Vector4 DissolveParams = Vector4.zero;
        public Color DissolveColor = Color.white;
        public Vector4 MainTexHSVG = new Vector4(0f, 1f, 1f, 1f);
        public string MainColorAdjustMaskFileName = "";

        public CustomShaderPayload CustomShader;

        public string ToJson()
        {
            var sb = new StringBuilder(512);
            sb.Append("{\"shader\":").Append(JsonStr(ShaderKind));
            if (IncludeAlbedoInJson && !string.IsNullOrEmpty(AlbedoFileName))
                sb.Append(",\"albedoTex\":").Append(JsonStr(AlbedoFileName));
            sb.Append(",\"color\":").Append(JsonVec4(BaseColor.r, BaseColor.g, BaseColor.b, BaseColor.a));
            sb.Append(",\"cutoff\":").Append(Fmt(Cutoff));
            sb.Append(",\"cull\":").Append(Cull);
            sb.Append(",\"blend\":").Append(JsonStr(Blend));

            sb.Append(",\"shadowEnabled\":").Append(ShadowEnabled ? "true" : "false");
            sb.Append(",\"shadowColor\":").Append(JsonVec3(ShadowColor.r, ShadowColor.g, ShadowColor.b));
            sb.Append(",\"shadowBorder\":").Append(Fmt(ShadowBorder));
            sb.Append(",\"shadowBlur\":").Append(Fmt(ShadowBlur));
            sb.Append(",\"shadowStrength\":").Append(Fmt(ShadowStrength));
            if (!string.IsNullOrEmpty(ShadowColorTexFileName))
                sb.Append(",\"shadowColorTex\":").Append(JsonStr(ShadowColorTexFileName));

            if (Shadow2ndEnabled)
            {
                sb.Append(",\"shadow2ndEnabled\":true");
                sb.Append(",\"shadow2ndColor\":").Append(JsonVec3(Shadow2ndColor.r, Shadow2ndColor.g, Shadow2ndColor.b));
                sb.Append(",\"shadow2ndBorder\":").Append(Fmt(Shadow2ndBorder));
                sb.Append(",\"shadow2ndBlur\":").Append(Fmt(Shadow2ndBlur));
                sb.Append(",\"shadow2ndStrength\":").Append(Fmt(Shadow2ndStrength));
            }

            sb.Append(",\"rimEnabled\":").Append(RimEnabled ? "true" : "false");
            sb.Append(",\"rimColor\":").Append(JsonVec3(RimColor.r, RimColor.g, RimColor.b));
            sb.Append(",\"rimBorder\":").Append(Fmt(RimBorder));
            sb.Append(",\"rimBlur\":").Append(Fmt(RimBlur));
            sb.Append(",\"rimPower\":").Append(Fmt(RimPower));
            sb.Append(",\"rimStrength\":").Append(Fmt(RimStrength));
            if (RimBlendMode != 0) sb.Append(",\"rimBlendMode\":").Append(RimBlendMode);
            if (RimShadowMask > 0.001f) sb.Append(",\"rimShadowMask\":").Append(Fmt(RimShadowMask));
            if (RimMainStrength > 0.001f) sb.Append(",\"rimMainStrength\":").Append(Fmt(RimMainStrength));
            if (Mathf.Abs(RimEnableLighting - 1f) > 0.005f) sb.Append(",\"rimEnableLighting\":").Append(Fmt(RimEnableLighting));
            if (RimDirStrength > 0.001f)
            {
                sb.Append(",\"rimDirStrength\":").Append(Fmt(RimDirStrength));
                sb.Append(",\"rimDirRange\":").Append(Fmt(RimDirRange));
                sb.Append(",\"rimIndirRange\":").Append(Fmt(RimIndirRange));
                sb.Append(",\"rimIndirBorder\":").Append(Fmt(RimIndirBorder));
                sb.Append(",\"rimIndirBlur\":").Append(Fmt(RimIndirBlur));
                sb.Append(",\"rimIndirColor\":").Append(JsonVec4(RimIndirColor.r, RimIndirColor.g, RimIndirColor.b, RimIndirColor.a));
            }
            if (Mathf.Abs(ShadowNormalStrength - 1f) > 0.005f) sb.Append(",\"shadowNormalStrength\":").Append(Fmt(ShadowNormalStrength));
            if (Mathf.Abs(Shadow2ndNormalStrength - 1f) > 0.005f) sb.Append(",\"shadow2ndNormalStrength\":").Append(Fmt(Shadow2ndNormalStrength));

            if (RimShadeEnabled)
            {
                sb.Append(",\"rimShadeEnabled\":true");
                sb.Append(",\"rimShadeColor\":").Append(JsonVec3(RimShadeColor.r, RimShadeColor.g, RimShadeColor.b));
                sb.Append(",\"rimShadeBorder\":").Append(Fmt(RimShadeBorder));
                sb.Append(",\"rimShadeBlur\":").Append(Fmt(RimShadeBlur));
                sb.Append(",\"rimShadePower\":").Append(Fmt(RimShadePower));
                sb.Append(",\"rimShadeStrength\":").Append(Fmt(RimShadeStrength));
            }

            sb.Append(",\"matcapEnabled\":").Append(MatcapEnabled ? "true" : "false");
            sb.Append(",\"matcapTex\":").Append(JsonStr(MatcapFileName ?? ""));
            if (!string.IsNullOrEmpty(MatcapMaskFileName))
                sb.Append(",\"matcapMaskTex\":").Append(JsonStr(MatcapMaskFileName));
            sb.Append(",\"matcapColor\":").Append(JsonVec3(MatcapColor.r, MatcapColor.g, MatcapColor.b));
            sb.Append(",\"matcapStrength\":").Append(Fmt(MatcapStrength));
            sb.Append(",\"matcapMode\":").Append(MatcapMode);
            if (MatcapMainStrength > 0.001f) sb.Append(",\"matcapMainStrength\":").Append(Fmt(MatcapMainStrength));
            if (MatcapShadowMask > 0.001f) sb.Append(",\"matcapShadowMask\":").Append(Fmt(MatcapShadowMask));
            if (Mathf.Abs(MatcapEnableLighting - 1f) > 0.005f) sb.Append(",\"matcapEnableLighting\":").Append(Fmt(MatcapEnableLighting));
            if (Mathf.Abs(MatcapNormalStrength - 1f) > 0.005f) sb.Append(",\"matcapNormalStrength\":").Append(Fmt(MatcapNormalStrength));
            if (!IsDefaultST(MatcapST))
                sb.Append(",\"matcapST\":").Append(JsonVec4(MatcapST.x, MatcapST.y, MatcapST.z, MatcapST.w));
            if (!string.IsNullOrEmpty(MatcapBumpMapFileName) && MatcapBumpScale > 0.001f)
            {
                sb.Append(",\"matcapBumpMapTex\":").Append(JsonStr(MatcapBumpMapFileName));
                sb.Append(",\"matcapBumpScale\":").Append(Fmt(MatcapBumpScale));
                if (!IsDefaultST(MatcapBumpMapST))
                    sb.Append(",\"matcapBumpMapST\":").Append(JsonVec4(MatcapBumpMapST.x, MatcapBumpMapST.y, MatcapBumpMapST.z, MatcapBumpMapST.w));
            }

            if (Matcap2ndEnabled)
            {
                sb.Append(",\"matcap2ndEnabled\":true");
                sb.Append(",\"matcap2ndTex\":").Append(JsonStr(Matcap2ndFileName ?? ""));
                if (!string.IsNullOrEmpty(Matcap2ndMaskFileName))
                    sb.Append(",\"matcap2ndMaskTex\":").Append(JsonStr(Matcap2ndMaskFileName));
                sb.Append(",\"matcap2ndColor\":").Append(JsonVec3(Matcap2ndColor.r, Matcap2ndColor.g, Matcap2ndColor.b));
                sb.Append(",\"matcap2ndStrength\":").Append(Fmt(Matcap2ndStrength));
                sb.Append(",\"matcap2ndMode\":").Append(Matcap2ndMode);
                if (Matcap2ndMainStrength > 0.001f) sb.Append(",\"matcap2ndMainStrength\":").Append(Fmt(Matcap2ndMainStrength));
                if (Matcap2ndShadowMask > 0.001f) sb.Append(",\"matcap2ndShadowMask\":").Append(Fmt(Matcap2ndShadowMask));
                if (Mathf.Abs(Matcap2ndEnableLighting - 1f) > 0.005f) sb.Append(",\"matcap2ndEnableLighting\":").Append(Fmt(Matcap2ndEnableLighting));
                if (Mathf.Abs(Matcap2ndNormalStrength - 1f) > 0.005f) sb.Append(",\"matcap2ndNormalStrength\":").Append(Fmt(Matcap2ndNormalStrength));
                if (!IsDefaultST(Matcap2ndST))
                    sb.Append(",\"matcap2ndST\":").Append(JsonVec4(Matcap2ndST.x, Matcap2ndST.y, Matcap2ndST.z, Matcap2ndST.w));
            }

            sb.Append(",\"emissionEnabled\":").Append(EmissionEnabled ? "true" : "false");
            sb.Append(",\"emissionTex\":").Append(JsonStr(EmissionFileName ?? ""));
            sb.Append(",\"emissionColor\":").Append(JsonVec3(EmissionColor.r, EmissionColor.g, EmissionColor.b));
            sb.Append(",\"emissionStrength\":").Append(Fmt(EmissionStrength));
            sb.Append(",\"emissionMainStrength\":").Append(Fmt(EmissionMainStrength));
            sb.Append(",\"emissionOpacity\":").Append(Fmt(EmissionOpacity));
            sb.Append(",\"emissionBlendMode\":").Append(EmissionBlendMode);
            sb.Append(",\"emissionLinear\":").Append(EmissionLinear ? "true" : "false");

            if (BacklightEnabled)
            {
                sb.Append(",\"backlightEnabled\":true");
                sb.Append(",\"backlightColor\":").Append(JsonVec3(BacklightColor.r, BacklightColor.g, BacklightColor.b));
                sb.Append(",\"backlightBorder\":").Append(Fmt(BacklightBorder));
                sb.Append(",\"backlightBlur\":").Append(Fmt(BacklightBlur));
                sb.Append(",\"backlightStrength\":").Append(Fmt(BacklightStrength));
                if (BacklightMainStrength > 0.001f) sb.Append(",\"backlightMainStrength\":").Append(Fmt(BacklightMainStrength));
            }
            if (HasBackfaceColor)
                sb.Append(",\"backfaceColor\":").Append(JsonVec3(BackfaceColor.r, BackfaceColor.g, BackfaceColor.b));

            if (ReflectionEnabled)
            {
                sb.Append(",\"reflectionEnabled\":true");
                sb.Append(",\"applyReflection\":").Append(ApplyReflection ? "true" : "false");
                sb.Append(",\"applySpecular\":").Append(ApplySpecular ? "true" : "false");
                sb.Append(",\"metallic\":").Append(Fmt(Metallic));
                sb.Append(",\"smoothness\":").Append(Fmt(Smoothness));
                if (Mathf.Abs(Reflectance - 0.04f) > 0.002f) sb.Append(",\"reflectance\":").Append(Fmt(Reflectance));
                if (ReflectionBlendMode != 0) sb.Append(",\"reflectionBlendMode\":").Append(ReflectionBlendMode);
                if (SpecularToon)
                {
                    sb.Append(",\"specularToon\":true");
                    sb.Append(",\"specularBorder\":").Append(Fmt(SpecularBorder));
                    sb.Append(",\"specularBlur\":").Append(Fmt(SpecularBlur));
                }
                if (AnisoEnabled)
                {
                    sb.Append(",\"anisoEnabled\":true");
                    sb.Append(",\"anisoScale\":").Append(Fmt(AnisoScale));
                    sb.Append(",\"anisoTangentWidth\":").Append(Fmt(AnisoTangentWidth));
                    sb.Append(",\"anisoBitangentWidth\":").Append(Fmt(AnisoBitangentWidth));
                    sb.Append(",\"anisoSpecularStrength\":").Append(Fmt(AnisoSpecularStrength));
                    if (Mathf.Abs(AnisoShift) > 0.001f) sb.Append(",\"anisoShift\":").Append(Fmt(AnisoShift));
                }
                sb.Append(",\"reflectionColor\":").Append(JsonVec3(ReflectionColor.r, ReflectionColor.g, ReflectionColor.b));
                sb.Append(",\"reflectionStrength\":").Append(Fmt(ReflectionColor.a));
                if (!string.IsNullOrEmpty(ReflectionColorTexFileName))
                {
                    sb.Append(",\"reflectionColorTex\":").Append(JsonStr(ReflectionColorTexFileName));
                    if (!IsDefaultST(ReflectionTexST))
                        sb.Append(",\"reflectionTexST\":").Append(JsonVec4(ReflectionTexST.x, ReflectionTexST.y, ReflectionTexST.z, ReflectionTexST.w));
                }
                if (ReflectionCubeOverride)
                {
                    sb.Append(",\"reflectionCubeOverride\":true");
                    sb.Append(",\"reflectionCubeColor\":").Append(JsonVec3(ReflectionCubeColor.r, ReflectionCubeColor.g, ReflectionCubeColor.b));
                    if (Mathf.Abs(ReflectionCubeEnableLighting - 1f) > 0.005f)
                        sb.Append(",\"reflectionCubeEnableLighting\":").Append(Fmt(ReflectionCubeEnableLighting));
                    if (!string.IsNullOrEmpty(ReflectionCubeTexFileName))
                        sb.Append(",\"reflectionCubeTex\":").Append(JsonStr(ReflectionCubeTexFileName));
                }
                if (Mathf.Abs(ReflectionNormalStrength - 1f) > 0.005f)
                    sb.Append(",\"reflectionNormalStrength\":").Append(Fmt(ReflectionNormalStrength));
                if (Mathf.Abs(SpecularNormalStrength - 1f) > 0.005f)
                    sb.Append(",\"specularNormalStrength\":").Append(Fmt(SpecularNormalStrength));
                if (GsaaStrength > 0.001f)
                    sb.Append(",\"gsaaStrength\":").Append(Fmt(GsaaStrength));
            }
            if (!string.IsNullOrEmpty(PackedMaskFileName))
                sb.Append(",\"packedMaskTex\":").Append(JsonStr(PackedMaskFileName));
            if (AsUnlit > 0.001f) sb.Append(",\"asUnlit\":").Append(Fmt(AsUnlit));
            if (Mathf.Abs(LightMinLimit - 0.05f) > 0.005f) sb.Append(",\"lightMinLimit\":").Append(Fmt(LightMinLimit));
            if (!string.IsNullOrEmpty(BumpMapFileName))
            {
                sb.Append(",\"bumpMapTex\":").Append(JsonStr(BumpMapFileName));
                sb.Append(",\"bumpScale\":").Append(Fmt(BumpScale));
                if (!IsDefaultST(BumpMapST))
                    sb.Append(",\"bumpMapST\":").Append(JsonVec4(BumpMapST.x, BumpMapST.y, BumpMapST.z, BumpMapST.w));
            }

            sb.Append(",\"outlineEnabled\":").Append(OutlineEnabled ? "true" : "false");
            sb.Append(",\"outlineColor\":").Append(JsonVec3(OutlineColor.r, OutlineColor.g, OutlineColor.b));
            sb.Append(",\"outlineWidth\":").Append(Fmt(OutlineWidth));
            if (Mathf.Abs(OutlineFixWidth - 0.5f) > 0.005f)
                sb.Append(",\"outlineFixWidth\":").Append(Fmt(OutlineFixWidth));
            if (!string.IsNullOrEmpty(OutlineWidthMaskFileName))
                sb.Append(",\"outlineWidthMaskTex\":").Append(JsonStr(OutlineWidthMaskFileName));
            if (!MatcapApplyTransparency) sb.Append(",\"matcapApplyTransparency\":false");
            if (!Matcap2ndApplyTransparency) sb.Append(",\"matcap2ndApplyTransparency\":false");
            if (!RimApplyTransparency) sb.Append(",\"rimApplyTransparency\":false");
            if (!ReflectionApplyTransparency) sb.Append(",\"reflectionApplyTransparency\":false");
            if (!string.IsNullOrEmpty(DissolveMaskFileName) || DissolveParams.x > 0.5f)
            {
                if (!string.IsNullOrEmpty(DissolveMaskFileName))
                    sb.Append(",\"dissolveMaskTex\":").Append(JsonStr(DissolveMaskFileName));
                sb.Append(",\"dissolveParams\":").Append(JsonVec4(DissolveParams.x, DissolveParams.y, DissolveParams.z, DissolveParams.w));
                sb.Append(",\"dissolveColor\":").Append(JsonVec4(DissolveColor.r, DissolveColor.g, DissolveColor.b, DissolveColor.a));
            }
            if (Mathf.Abs(MainTexHSVG.x) > 0.0005f || Mathf.Abs(MainTexHSVG.y - 1f) > 0.0005f || Mathf.Abs(MainTexHSVG.z - 1f) > 0.0005f || Mathf.Abs(MainTexHSVG.w - 1f) > 0.0005f)
                sb.Append(",\"mainTexHSVG\":").Append(JsonVec4(MainTexHSVG.x, MainTexHSVG.y, MainTexHSVG.z, MainTexHSVG.w));
            if (!string.IsNullOrEmpty(MainColorAdjustMaskFileName))
                sb.Append(",\"colorAdjustMaskTex\":").Append(JsonStr(MainColorAdjustMaskFileName));
            if (CustomShader != null)
                sb.Append(",\"customShader\":").Append(CustomShader.ToJson());
            sb.Append("}");
            return sb.ToString();
        }

        private static bool IsDefaultST(Vector4 st) =>
            Mathf.Abs(st.x - 1f) < 0.001f && Mathf.Abs(st.y - 1f) < 0.001f
            && Mathf.Abs(st.z) < 0.001f && Mathf.Abs(st.w) < 0.001f;
        private static string Fmt(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "0" : v.ToString("0.####", CultureInfo.InvariantCulture);
        private static string JsonVec3(float a, float b, float c) => $"[{Fmt(a)},{Fmt(b)},{Fmt(c)}]";
        private static string JsonVec4(float a, float b, float c, float d) => $"[{Fmt(a)},{Fmt(b)},{Fmt(c)},{Fmt(d)}]";
        internal static string JsonStr(string s)
        {
            if (s == null) return "\"\"";
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "") + "\"";
        }
    }

    internal sealed class AnyModelTextureBank
    {
        public readonly Dictionary<string, byte[]> Textures = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        public readonly Dictionary<string, bool> HasPartialAlpha = new Dictionary<string, bool>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _cache = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly int _maxSide;

        public AnyModelTextureBank(int maxSide)
        {
            _maxSide = Mathf.Clamp(maxSide, 128, 4096);
        }

        public string ExportMatcapTexture(Texture tex, float lod, string hintName)
        {
            if (tex == null) return "";
            float clampedLod = Mathf.Clamp(lod, 0f, 8f);
            if (clampedLod < 0.25f) return ExportTexture(tex, null, Color.white, hintName);
            string key = $"mclod_v2_{tex.GetInstanceID()}_{clampedLod:0.##}";
            if (_cache.TryGetValue(key, out string existing)) return existing;

            // True linear-space 2x mip-pyramid with trilinear level blend (matches hardware tex2Dlod(_MatCapTex, lod) without blocky artifacts!)
            int srcMax = Mathf.Clamp(Mathf.Max(tex.width, tex.height), 16, 512);
            int srcSide = 16;
            while (srcSide * 2 <= srcMax && srcSide < 256) srcSide *= 2;
            var prevRt = RenderTexture.active;
            var rtSrc = RenderTexture.GetTemporary(srcSide, srcSide, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var copy = new Texture2D(srcSide, srcSide, TextureFormat.RGBA32, false, false);
            byte[] png;
            try
            {
                rtSrc.filterMode = FilterMode.Bilinear;
                Graphics.Blit(tex, rtSrc);
                RenderTexture.active = rtSrc;
                copy.ReadPixels(new Rect(0, 0, srcSide, srcSide), 0, 0);
                copy.Apply();
                Color32[] srcPx = copy.GetPixels32();

                var mips = new List<float[]>();
                var mipSizes = new List<int>();
                var baseMip = new float[srcSide * srcSide * 4];
                for (int i = 0; i < srcPx.Length; i++)
                {
                    baseMip[i * 4]     = Mathf.GammaToLinearSpace(srcPx[i].r / 255f);
                    baseMip[i * 4 + 1] = Mathf.GammaToLinearSpace(srcPx[i].g / 255f);
                    baseMip[i * 4 + 2] = Mathf.GammaToLinearSpace(srcPx[i].b / 255f);
                    baseMip[i * 4 + 3] = srcPx[i].a / 255f;
                }
                mips.Add(baseMip);
                mipSizes.Add(srcSide);

                int curSide = srcSide;
                while (curSide > 2)
                {
                    int nextSide = curSide / 2;
                    float[] prevM = mips[mips.Count - 1];
                    var nextM = new float[nextSide * nextSide * 4];
                    for (int y = 0; y < nextSide; y++)
                    {
                        int sy = y * 2;
                        for (int x = 0; x < nextSide; x++)
                        {
                            int sx = x * 2;
                            int i00 = (sy * curSide + sx) * 4;
                            int i10 = i00 + 4;
                            int i01 = i00 + curSide * 4;
                            int i11 = i01 + 4;
                            int di = (y * nextSide + x) * 4;
                            nextM[di]     = 0.25f * (prevM[i00]     + prevM[i10]     + prevM[i01]     + prevM[i11]);
                            nextM[di + 1] = 0.25f * (prevM[i00 + 1] + prevM[i10 + 1] + prevM[i01 + 1] + prevM[i11 + 1]);
                            nextM[di + 2] = 0.25f * (prevM[i00 + 2] + prevM[i10 + 2] + prevM[i01 + 2] + prevM[i11 + 2]);
                            nextM[di + 3] = 0.25f * (prevM[i00 + 3] + prevM[i10 + 3] + prevM[i01 + 3] + prevM[i11 + 3]);
                        }
                    }
                    mips.Add(nextM);
                    mipSizes.Add(nextSide);
                    curSide = nextSide;
                }

                // Unity computes mip LOD relative to native texture size; adjust if we capped srcSide
                float nativeMax = Mathf.Max(tex.width, tex.height, 16);
                float lodOffset = Mathf.Log(nativeMax / srcSide, 2f);
                float effLod = Mathf.Clamp(clampedLod - lodOffset, 0f, mips.Count - 1);
                int lo = Mathf.Clamp(Mathf.FloorToInt(effLod), 0, mips.Count - 1);
                int hi = Mathf.Clamp(lo + 1, 0, mips.Count - 1);
                float frac = Mathf.Clamp01(effLod - lo);

                const int outSide = 128;
                var outPx = new Color32[outSide * outSide];
                float[] mLo = mips[lo], mHi = mips[hi];
                int sLo = mipSizes[lo], sHi = mipSizes[hi];

                void SampleBilin(float[] buf, int side, float u, float v, out float r, out float g, out float b, out float a)
                {
                    float fx = Mathf.Clamp(u * side - 0.5f, 0f, side - 1f);
                    float fy = Mathf.Clamp(v * side - 0.5f, 0f, side - 1f);
                    int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
                    int x1 = Mathf.Min(x0 + 1, side - 1), y1 = Mathf.Min(y0 + 1, side - 1);
                    float tx = fx - x0, ty = fy - y0;
                    int i00 = (y0 * side + x0) * 4, i10 = (y0 * side + x1) * 4;
                    int i01 = (y1 * side + x0) * 4, i11 = (y1 * side + x1) * 4;
                    float w00 = (1f - tx) * (1f - ty), w10 = tx * (1f - ty), w01 = (1f - tx) * ty, w11 = tx * ty;
                    r = buf[i00]     * w00 + buf[i10]     * w10 + buf[i01]     * w01 + buf[i11]     * w11;
                    g = buf[i00 + 1] * w00 + buf[i10 + 1] * w10 + buf[i01 + 1] * w01 + buf[i11 + 1] * w11;
                    b = buf[i00 + 2] * w00 + buf[i10 + 2] * w10 + buf[i01 + 2] * w01 + buf[i11 + 2] * w11;
                    a = buf[i00 + 3] * w00 + buf[i10 + 3] * w10 + buf[i01 + 3] * w01 + buf[i11 + 3] * w11;
                }

                for (int y = 0; y < outSide; y++)
                {
                    float v = (y + 0.5f) / outSide;
                    for (int x = 0; x < outSide; x++)
                    {
                        float u = (x + 0.5f) / outSide;
                        SampleBilin(mLo, sLo, u, v, out float r0, out float g0, out float b0, out float a0);
                        SampleBilin(mHi, sHi, u, v, out float r1, out float g1, out float b1, out float a1);
                        float rl = Mathf.LinearToGammaSpace(Mathf.Lerp(r0, r1, frac));
                        float gl = Mathf.LinearToGammaSpace(Mathf.Lerp(g0, g1, frac));
                        float bl = Mathf.LinearToGammaSpace(Mathf.Lerp(b0, b1, frac));
                        float al = Mathf.Lerp(a0, a1, frac);
                        outPx[y * outSide + x] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(rl * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(gl * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(bl * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(al * 255f), 0, 255));
                    }
                }

                var outTex = new Texture2D(outSide, outSide, TextureFormat.RGBA32, false, false);
                try
                {
                    outTex.SetPixels32(outPx);
                    outTex.Apply();
                    png = outTex.EncodeToPNG();
                }
                finally { UnityEngine.Object.DestroyImmediate(outTex); }
            }
            finally
            {
                RenderTexture.active = prevRt;
                RenderTexture.ReleaseTemporary(rtSrc);
                UnityEngine.Object.DestroyImmediate(copy);
            }
            string fileName = SanitizeFileName(hintName) + "_" + ShortHash(png) + ".png";
            if (!Textures.ContainsKey(fileName))
            {
                Textures[fileName] = png;
                HasPartialAlpha[fileName] = false;
            }
            _cache[key] = fileName;
            return fileName;
        }

        public string ExportTexture(Texture tex, Texture alphaMask, Color fallbackColor, string hintName,
                                    int alphaMaskMode = 2, float alphaMaskScale = 1f, float alphaMaskValue = 0f)
        {
            string key = (tex != null ? tex.GetInstanceID().ToString() : "solid_" + ColorUtility.ToHtmlStringRGBA(fallbackColor))
                         + "_" + (alphaMask != null && alphaMaskMode > 0 ? $"{alphaMask.GetInstanceID()}_{alphaMaskMode}_{alphaMaskScale:0.##}_{alphaMaskValue:0.##}" : "noalpha");
            if (_cache.TryGetValue(key, out string existing))
                return existing;

            byte[] png;
            bool partialAlpha = false;
            if (tex != null)
            {
                png = EncodeTextureToPng(tex, alphaMaskMode > 0 ? alphaMask : null, _maxSide, out partialAlpha, alphaMaskMode, alphaMaskScale, alphaMaskValue);
            }
            else if (alphaMask != null && alphaMaskMode > 0)
            {
                // Solid base color + AlphaMask (e.g. Poiyomi/lilToon Lashes, lace, fishnet with _MainTex=null and _AlphaMask set!)
                int w = Mathf.Max(1, alphaMask.width);
                int h = Mathf.Max(1, alphaMask.height);
                if (Mathf.Max(w, h) > _maxSide)
                {
                    float s = (float)_maxSide / Mathf.Max(w, h);
                    w = Mathf.Max(1, Mathf.RoundToInt(w * s));
                    h = Mathf.Max(1, Mathf.RoundToInt(h * s));
                }
                Color32[] maskPixels = ReadLinearPixels(alphaMask, w, h);
                var solid = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
                try
                {
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(fallbackColor.r * 255f), 0, 255);
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(fallbackColor.g * 255f), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(fallbackColor.b * 255f), 0, 255);
                    float baseA = fallbackColor.a;
                    int n = w * h;
                    var outPx = new Color32[n];
                    int semiCount = 0;
                    for (int i = 0; i < n; i++)
                    {
                        float m = maskPixels != null ? Mathf.Clamp01((maskPixels[i].r / 255f) * alphaMaskScale + alphaMaskValue) : 1f;
                        float outA = alphaMaskMode == 1 ? m
                                   : alphaMaskMode == 2 ? (baseA * m)
                                   : alphaMaskMode == 3 ? Mathf.Clamp01(baseA + m)
                                   : Mathf.Clamp01(baseA - m);
                        byte ab = (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255);
                        if (ab > 8 && ab < 247) semiCount++;
                        outPx[i] = new Color32(r, g, b, ab);
                    }
                    partialAlpha = n > 0 && (semiCount * 200 > n);
                    solid.SetPixels32(outPx);
                    solid.Apply();
                    png = solid.EncodeToPNG();
                }
                finally { UnityEngine.Object.DestroyImmediate(solid); }
            }
            else
            {
                partialAlpha = fallbackColor.a > 0.03f && fallbackColor.a < 0.97f;
                var solid = new Texture2D(4, 4, TextureFormat.RGBA32, false, false);
                var cols = new Color[16];
                for (int i = 0; i < cols.Length; i++) cols[i] = fallbackColor;
                solid.SetPixels(cols);
                solid.Apply();
                png = solid.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(solid);
            }

            string clean = SanitizeFileName(string.IsNullOrEmpty(hintName) ? "tex" : hintName);
            string hash = ShortHash(png);
            string fileName = $"{clean}_{hash}.png";
            if (!Textures.ContainsKey(fileName))
            {
                Textures[fileName] = png;
                HasPartialAlpha[fileName] = partialAlpha;
            }
            _cache[key] = fileName;
            return fileName;
        }

        /// <summary>Packs Metallic(R), Smoothness(G), ShadowStrengthMask(B), RimMask(A) into one compact RGBA texture.</summary>
        public string ExportPackedPbrMask(Texture metallicMap, Texture smoothnessMap, Texture shadowMask, Texture rimTex,
                                          float defaultMetallic, float defaultSmoothness, string hintName)
        {
            if (metallicMap == null && smoothnessMap == null && shadowMask == null && rimTex == null) return "";
            string key = $"pbr_{(metallicMap ? metallicMap.GetInstanceID() : 0)}_{(smoothnessMap ? smoothnessMap.GetInstanceID() : 0)}_{(shadowMask ? shadowMask.GetInstanceID() : 0)}_{(rimTex ? rimTex.GetInstanceID() : 0)}_{defaultMetallic:0.##}_{defaultSmoothness:0.##}";
            if (_cache.TryGetValue(key, out string existing)) return existing;

            Texture refTex = metallicMap ?? smoothnessMap ?? shadowMask ?? rimTex;
            int w = Mathf.Max(4, refTex.width);
            int h = Mathf.Max(4, refTex.height);
            int maxMask = Mathf.Min(_maxSide, 512);
            if (Mathf.Max(w, h) > maxMask)
            {
                float s = (float)maxMask / Mathf.Max(w, h);
                w = Mathf.Max(4, Mathf.RoundToInt(w * s));
                h = Mathf.Max(4, Mathf.RoundToInt(h * s));
            }

            Color32[] metPx = ReadLinearPixels(metallicMap, w, h);
            Color32[] smPx = ReadLinearPixels(smoothnessMap, w, h);
            Color32[] shPx = ReadLinearPixels(shadowMask, w, h);
            Color32[] rmPx = ReadLinearPixels(rimTex, w, h);

            int n = w * h;
            var outPx = new Color32[n];
            for (int i = 0; i < n; i++)
            {
                float met = metPx != null ? (metPx[i].r / 255f) * defaultMetallic : defaultMetallic;
                float sm;
                if (smPx != null) sm = (smPx[i].r / 255f) * defaultSmoothness;
                else if (metPx != null) sm = (metPx[i].a / 255f) * defaultSmoothness;
                else sm = defaultSmoothness;
                float sh = shPx != null ? (shPx[i].r / 255f) : 1f;
                float rm = rmPx != null ? ((rmPx[i].r * 0.299f + rmPx[i].g * 0.587f + rmPx[i].b * 0.114f) / 255f) * (rmPx[i].a / 255f) : 1f;
                outPx[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(met * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(sm * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(sh * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(rm * 255f), 0, 255));
            }

            var texOut = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            byte[] png;
            try
            {
                texOut.SetPixels32(outPx);
                texOut.Apply();
                png = texOut.EncodeToPNG();
            }
            finally { UnityEngine.Object.DestroyImmediate(texOut); }

            string clean = SanitizeFileName(string.IsNullOrEmpty(hintName) ? "pbr" : hintName);
            string fileName = $"{clean}_{ShortHash(png)}.png";
            if (!Textures.ContainsKey(fileName))
            {
                Textures[fileName] = png;
                HasPartialAlpha[fileName] = false;
            }
            _cache[key] = fileName;
            return fileName;
        }

        /// <summary>Exports a single-channel mask texture honoring authored channel (0=R,1=G,2=B,3=A) and invert flag.</summary>
        public string ExportMaskTexture(Texture mask, int channel, bool invert, string hintName)
        {
            if (mask == null) return "";
            int ch = Mathf.Clamp(channel, 0, 3);
            string key = $"mask_{mask.GetInstanceID()}_{ch}_{(invert ? 1 : 0)}";
            if (_cache.TryGetValue(key, out string existing)) return existing;

            int w = Mathf.Max(4, mask.width);
            int h = Mathf.Max(4, mask.height);
            int maxMask = Mathf.Min(_maxSide, 1024);
            if (Mathf.Max(w, h) > maxMask)
            {
                float s = (float)maxMask / Mathf.Max(w, h);
                w = Mathf.Max(4, Mathf.RoundToInt(w * s));
                h = Mathf.Max(4, Mathf.RoundToInt(h * s));
            }
            Color32[] px = ReadLinearPixels(mask, w, h);
            if (px == null) return "";
            var outPx = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                byte raw = ch == 0 ? px[i].r : ch == 1 ? px[i].g : ch == 2 ? px[i].b : px[i].a;
                byte val = invert ? (byte)(255 - raw) : raw;
                outPx[i] = new Color32(val, val, val, 255);
            }
            var texOut = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            byte[] png;
            try
            {
                texOut.SetPixels32(outPx);
                texOut.Apply();
                png = texOut.EncodeToPNG();
            }
            finally { UnityEngine.Object.DestroyImmediate(texOut); }

            string clean = SanitizeFileName(string.IsNullOrEmpty(hintName) ? "mask" : hintName);
            string fileName = $"{clean}_{ShortHash(png)}.png";
            if (!Textures.ContainsKey(fileName))
            {
                Textures[fileName] = png;
                HasPartialAlpha[fileName] = false;
            }
            _cache[key] = fileName;
            return fileName;
        }

        private static float ToneMapHighlight(float v)
        {
            v = Mathf.Max(0f, v);
            return v > 0.85f ? (0.85f + 0.15f * (v - 0.85f) / (0.15f + (v - 0.85f))) : v;
        }

        /// <summary>Bakes a Unity Cubemap (e.g. Poiyomi metallic _CubeMap) into a crisp 512x512 spherical MatCap PNG.</summary>
        public string ExportCubemapAsMatcap(Cubemap cube, string hintName, float intensity = 1f)
        {
            if (cube == null) return "";
            float clampedInt = Mathf.Clamp(intensity, 0.1f, 5f);
            string key = $"cubemc_{cube.GetInstanceID()}_{clampedInt:0.##}";
            if (_cache.TryGetValue(key, out string existing)) return existing;

            byte[] png = null;

            // Fast, seam-free path: if this Cubemap was imported from a 2D Spheremap image (generateCubemap == 6),
            // load the original spherical image directly and apply linear-space intensity + highlight roll-off!
            string assetPath = UnityEditor.AssetDatabase.GetAssetPath(cube);
            var importer = !string.IsNullOrEmpty(assetPath) ? UnityEditor.AssetImporter.GetAtPath(assetPath) as UnityEditor.TextureImporter : null;
            if (importer != null && importer.generateCubemap == UnityEditor.TextureImporterGenerateCubemap.Spheremap
                && File.Exists(assetPath)
                && (assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                    || assetPath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                    || assetPath.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)))
            {
                var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                try
                {
                    if (ImageConversion.LoadImage(raw, File.ReadAllBytes(assetPath), false))
                    {
                        int outW = Mathf.Min(raw.width, 512);
                        int outH = Mathf.Min(raw.height, 512);
                        var rtS = RenderTexture.GetTemporary(outW, outH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                        var prevRt = RenderTexture.active;
                        var scaled = new Texture2D(outW, outH, TextureFormat.RGBA32, false, false);
                        try
                        {
                            Graphics.Blit(raw, rtS);
                            RenderTexture.active = rtS;
                            scaled.ReadPixels(new Rect(0, 0, outW, outH), 0, 0);
                            scaled.Apply();
                            Color32[] px = scaled.GetPixels32();
                            bool isSrgb = importer.sRGBTexture;
                            for (int i = 0; i < px.Length; i++)
                            {
                                float r = px[i].r / 255f, g = px[i].g / 255f, b = px[i].b / 255f;
                                if (isSrgb) { r = Mathf.GammaToLinearSpace(r); g = Mathf.GammaToLinearSpace(g); b = Mathf.GammaToLinearSpace(b); }
                                r = Mathf.LinearToGammaSpace(ToneMapHighlight(r * clampedInt));
                                g = Mathf.LinearToGammaSpace(ToneMapHighlight(g * clampedInt));
                                b = Mathf.LinearToGammaSpace(ToneMapHighlight(b * clampedInt));
                                px[i] = new Color32(
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255),
                                    (byte)Mathf.Clamp(Mathf.RoundToInt(b * 255f), 0, 255),
                                    255);
                            }
                            scaled.SetPixels32(px);
                            scaled.Apply();
                            png = scaled.EncodeToPNG();
                        }
                        finally
                        {
                            RenderTexture.active = prevRt;
                            RenderTexture.ReleaseTemporary(rtS);
                            UnityEngine.Object.DestroyImmediate(scaled);
                        }
                    }
                }
                catch { png = null; }
                finally { UnityEngine.Object.DestroyImmediate(raw); }
            }

            // General fallback for true 6-face .cubemap, equirectangular HDR/EXR, or procedural cubemaps
            if (png == null)
            {
                int faceSize = Mathf.Clamp(cube.width, 32, 512);
                var faces = new Color[6][];
                var tmpFace = new Texture2D(cube.width, cube.height, cube.format, false, true);
                var rt = RenderTexture.GetTemporary(faceSize, faceSize, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                var prev = RenderTexture.active;
                var readable = new Texture2D(faceSize, faceSize, TextureFormat.RGBAHalf, false, true);
                bool isSrgb = importer != null && importer.sRGBTexture;
                try
                {
                    for (int f = 0; f < 6; f++)
                    {
                        try
                        {
                            Graphics.CopyTexture(cube, f, 0, tmpFace, 0, 0);
                            Graphics.Blit(tmpFace, rt);
                            RenderTexture.active = rt;
                            readable.ReadPixels(new Rect(0, 0, faceSize, faceSize), 0, 0);
                            readable.Apply();
                            faces[f] = readable.GetPixels();
                        }
                        catch
                        {
                            if (cube.isReadable)
                            {
                                Color[] c = cube.GetPixels((CubemapFace)f, 0);
                                var arr = new Color[faceSize * faceSize];
                                for (int y = 0; y < faceSize; y++)
                                    for (int x = 0; x < faceSize; x++)
                                    {
                                        int sx = x * cube.width / faceSize;
                                        int sy = y * cube.height / faceSize;
                                        arr[y * faceSize + x] = c[sy * cube.width + sx];
                                    }
                                faces[f] = arr;
                            }
                        }
                    }
                }
                finally
                {
                    RenderTexture.active = prev;
                    RenderTexture.ReleaseTemporary(rt);
                    UnityEngine.Object.DestroyImmediate(readable);
                    UnityEngine.Object.DestroyImmediate(tmpFace);
                }

                if (faces[0] == null) return "";

                Color SampleFaceBilinear(Color[] face, float u, float v)
                {
                    float fx = Mathf.Clamp(u * (faceSize - 1), 0f, faceSize - 1.001f);
                    float fy = Mathf.Clamp(v * (faceSize - 1), 0f, faceSize - 1.001f);
                    int x0 = (int)fx, y0 = (int)fy;
                    int x1 = Mathf.Min(x0 + 1, faceSize - 1), y1 = Mathf.Min(y0 + 1, faceSize - 1);
                    float tx = fx - x0, ty = fy - y0;
                    Color c00 = face[y0 * faceSize + x0];
                    Color c10 = face[y0 * faceSize + x1];
                    Color c01 = face[y1 * faceSize + x0];
                    Color c11 = face[y1 * faceSize + x1];
                    return Color.Lerp(Color.Lerp(c00, c10, tx), Color.Lerp(c01, c11, tx), ty);
                }

                bool flipTopY = SystemInfo.graphicsUVStartsAtTop;
                Color32 SampleCube(Vector3 dir)
                {
                    float ax = Mathf.Abs(dir.x), ay = Mathf.Abs(dir.y), az = Mathf.Abs(dir.z);
                    int f; float sc, tc, ma;
                    if (ax >= ay && ax >= az)
                    {
                        ma = ax;
                        if (dir.x > 0f) { f = 0; sc = -dir.z; tc = -dir.y; } // +X
                        else            { f = 1; sc =  dir.z; tc = -dir.y; } // -X
                    }
                    else if (ay >= ax && ay >= az)
                    {
                        ma = ay;
                        if (dir.y > 0f) { f = 2; sc =  dir.x; tc =  dir.z; } // +Y
                        else            { f = 3; sc =  dir.x; tc = -dir.z; } // -Y
                    }
                    else
                    {
                        ma = az;
                        if (dir.z > 0f) { f = 4; sc =  dir.x; tc = -dir.y; } // +Z
                        else            { f = 5; sc = -dir.x; tc = -dir.y; } // -Z
                    }
                    if (faces[f] == null || ma < 1e-6f) return new Color32(20, 20, 20, 255);
                    float u = 0.5f * (sc / ma + 1f);
                    float v = flipTopY ? 0.5f * (tc / ma + 1f) : 0.5f * (-tc / ma + 1f);
                    Color c = SampleFaceBilinear(faces[f], u, v);
                    float r = c.r, g = c.g, b = c.b;
                    if (isSrgb) { r = Mathf.GammaToLinearSpace(Mathf.Clamp01(r)); g = Mathf.GammaToLinearSpace(Mathf.Clamp01(g)); b = Mathf.GammaToLinearSpace(Mathf.Clamp01(b)); }
                    r = Mathf.LinearToGammaSpace(ToneMapHighlight(r * clampedInt));
                    g = Mathf.LinearToGammaSpace(ToneMapHighlight(g * clampedInt));
                    b = Mathf.LinearToGammaSpace(ToneMapHighlight(b * clampedInt));
                    return new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(b * 255f), 0, 255),
                        255);
                }

                const int outSize = 512;
                var outPx = new Color32[outSize * outSize];
                Vector3 view = new Vector3(0f, 0f, -1f);
                for (int y = 0; y < outSize; y++)
                {
                    float ny = (y / (float)(outSize - 1)) * 2f - 1f;
                    for (int x = 0; x < outSize; x++)
                    {
                        float nx = (x / (float)(outSize - 1)) * 2f - 1f;
                        float r2 = nx * nx + ny * ny;
                        // Clamp outside the unit disk to radius 0.99 to avoid flat-grey silhouette borders
                        if (r2 > 0.9801f)
                        {
                            float inv = 0.99f / Mathf.Sqrt(r2);
                            nx *= inv; ny *= inv; r2 = 0.9801f;
                        }
                        Vector3 n = new Vector3(nx, ny, Mathf.Sqrt(1f - r2));
                        Vector3 refl = Vector3.Reflect(view, n);
                        outPx[y * outSize + x] = SampleCube(refl);
                    }
                }

                var outTex = new Texture2D(outSize, outSize, TextureFormat.RGBA32, false, false);
                try
                {
                    outTex.SetPixels32(outPx);
                    outTex.Apply();
                    png = outTex.EncodeToPNG();
                }
                finally { UnityEngine.Object.DestroyImmediate(outTex); }
            }

            string clean = SanitizeFileName(string.IsNullOrEmpty(hintName) ? "cubemc" : hintName);
            string fileName = $"{clean}_{ShortHash(png)}.png";
            if (!Textures.ContainsKey(fileName))
            {
                Textures[fileName] = png;
                HasPartialAlpha[fileName] = false;
            }
            _cache[key] = fileName;
            return fileName;
        }

        private static Color32[] ReadLinearPixels(Texture src, int w, int h)
        {
            if (src == null) return null;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var prev = RenderTexture.active;
            var readable = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                readable.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                readable.Apply();
                return readable.GetPixels32();
            }
            finally
            {
                RenderTexture.active = prev;
                UnityEngine.Object.DestroyImmediate(readable);
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        // Some source PNGs store Z,Y,X,Y. Unity normal import then packs
        // Z into alpha and discards X, so recover X before the importer swizzle.
        private static bool RecoverSourceNormal(Texture tex, Color32[] pixels, int width, int height)
        {
            string path = UnityEditor.AssetDatabase.GetAssetPath(tex);
            if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return false;
            var raw = new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try
            {
                if (!ImageConversion.LoadImage(raw,File.ReadAllBytes(path),false)) return false;
                var src = raw.GetPixels32();
                int hits=0, count=0;
                for(int i=0;i<src.Length;i+=Math.Max(1,src.Length/509))
                {
                    var c=src[i]; count++;
                    float x=c.b/127.5f-1, y=c.g/127.5f-1, z=c.r/127.5f-1;
                    if(c.r>210 && Math.Abs(c.a-c.g)<10 && Math.Abs(x*x+y*y+z*z-1)<.12f) hits++;
                }
                if(hits<count*.8f) return false;
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                {
                    var c=src[(y*raw.height/height)*raw.width+x*raw.width/width];
                    pixels[y*width+x]=new Color32(255,c.g,c.g,c.b);
                }
                return true;
            }
            finally { UnityEngine.Object.DestroyImmediate(raw); }
        }

        private static string GetDiskCacheDir()
        {
            try
            {
                string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Library", "AnyModelExportCache");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
            catch { return null; }
        }

        private static string BuildAssetDiskKey(string kind, Texture tex, Texture alphaMask, int maxSide, int alphaMaskMode, float alphaMaskScale, float alphaMaskValue)
        {
            if (tex == null) return null;
            string path = UnityEditor.AssetDatabase.GetAssetPath(tex);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            string guid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) return null;
            long mtime = File.GetLastWriteTimeUtc(path).Ticks;
            string metaPath = path + ".meta";
            long metaTicks = File.Exists(metaPath) ? File.GetLastWriteTimeUtc(metaPath).Ticks : 0L;
            string aPart = "";
            if (alphaMask != null && alphaMaskMode > 0)
            {
                string ap = UnityEditor.AssetDatabase.GetAssetPath(alphaMask);
                if (string.IsNullOrEmpty(ap) || !File.Exists(ap)) return null;
                long am = File.GetLastWriteTimeUtc(ap).Ticks;
                string amp = ap + ".meta";
                long amMeta = File.Exists(amp) ? File.GetLastWriteTimeUtc(amp).Ticks : 0L;
                aPart = $"{UnityEditor.AssetDatabase.AssetPathToGUID(ap)}_{am}_{amMeta}_{alphaMaskMode}_{alphaMaskScale:0.###}_{alphaMaskValue:0.###}";
            }
            return ShortHash(Encoding.UTF8.GetBytes($"v1|{kind}|{guid}|{mtime}|{metaTicks}|{tex.width}x{tex.height}|{maxSide}|{aPart}"));
        }

        private static bool TryLoadDiskCache(string cacheKey, out byte[] png, out bool partialAlpha)
        {
            png = null;
            partialAlpha = false;
            if (string.IsNullOrEmpty(cacheKey)) return false;
            try
            {
                string dir = GetDiskCacheDir();
                if (dir == null) return false;
                string fPng = Path.Combine(dir, cacheKey + ".png");
                string fAlpha = Path.Combine(dir, cacheKey + ".a");
                if (!File.Exists(fPng) || !File.Exists(fAlpha)) return false;
                png = File.ReadAllBytes(fPng);
                partialAlpha = File.ReadAllText(fAlpha).Trim() == "1";
                return png.Length > 24;
            }
            catch { return false; }
        }

        private static void SaveDiskCache(string cacheKey, byte[] png, bool partialAlpha)
        {
            if (string.IsNullOrEmpty(cacheKey) || png == null || png.Length < 24) return;
            try
            {
                string dir = GetDiskCacheDir();
                if (dir == null) return;
                File.WriteAllBytes(Path.Combine(dir, cacheKey + ".png"), png);
                File.WriteAllText(Path.Combine(dir, cacheKey + ".a"), partialAlpha ? "1" : "0");
            }
            catch { }
        }

        private static bool TryCopyRawOpaquePng(Texture src, int targetW, int targetH, out byte[] png)
        {
            png = null;
            try
            {
                string path = UnityEditor.AssetDatabase.GetAssetPath(src);
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return false;
                var importer = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
                if (importer == null || importer.textureType != UnityEditor.TextureImporterType.Default
                    || !importer.sRGBTexture
                    || importer.convertToNormalmap || importer.alphaSource == UnityEditor.TextureImporterAlphaSource.FromGrayScale
                    || importer.DoesSourceTextureHaveAlpha())
                    return false;
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length < 29 || bytes[0] != 0x89 || bytes[1] != 0x50 || bytes[2] != 0x4E || bytes[3] != 0x47) return false;
                int pw = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
                int ph = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
                if (pw != targetW || ph != targetH) return false;
                if (bytes[24] != 8 || (bytes[25] != 2 && bytes[25] != 6) || bytes[28] != 0) return false;
                png = bytes;
                return true;
            }
            catch { return false; }
        }

        public string ExportNormalMap(Texture tex, string hintName)
        {
            if (tex == null) return "";
            string key = "nrm_" + tex.GetInstanceID();
            if (_cache.TryGetValue(key, out string existing))
                return existing;

            int w = Mathf.Max(1, tex.width);
            int h = Mathf.Max(1, tex.height);
            int maxNrm = Mathf.Min(_maxSide, 1024);
            if (Mathf.Max(w, h) > maxNrm)
            {
                float s = (float)maxNrm / Mathf.Max(w, h);
                w = Mathf.Max(1, Mathf.RoundToInt(w * s));
                h = Mathf.Max(1, Mathf.RoundToInt(h * s));
            }

            string diskKey = BuildAssetDiskKey("nrm", tex, null, maxNrm, 0, 1f, 0f);
            byte[] png;
            if (!TryLoadDiskCache(diskKey, out png, out _))
            {
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                var prev = RenderTexture.active;
                Texture2D readable = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
                try
                {
                    Graphics.Blit(tex, rt);
                    RenderTexture.active = rt;
                    readable.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    readable.Apply();

                    Color32[] pixels = readable.GetPixels32();
                    // DXT5nm stores X in alpha. The unused blue channel may contain green instead of zero.
                    int sampleStep = Mathf.Max(1, pixels.Length / 256);
                    int dxt5Hits = 0, samples = 0, alphaData = 0, rgHits = 0, duplicate = 0;
                    for (int i = 0; i < pixels.Length; i += sampleStep)
                    {
                        samples++;
                        if (pixels[i].r > 245) dxt5Hits++;
                        if (Math.Abs(pixels[i].g-pixels[i].b)<4) duplicate++;
                        if (pixels[i].a < 250) alphaData++;
                        if (pixels[i].b < 5 && pixels[i].a == 255) rgHits++;
                    }
                    bool packedAlpha = dxt5Hits > samples * .98f && alphaData > samples * .5f;
                    if (!packedAlpha && dxt5Hits > samples*.98f && duplicate > samples*.95f)
                        packedAlpha = RecoverSourceNormal(tex,pixels,w,h);
                    if (samples > 0 && (packedAlpha || rgHits > samples * .98f))
                    {
                        for (int i = 0; i < pixels.Length; i++)
                        {
                            float nx = ((packedAlpha ? pixels[i].a : pixels[i].r) / 255f) * 2f - 1f;
                            float ny = (pixels[i].g / 255f) * 2f - 1f;
                            float nz = Mathf.Sqrt(Mathf.Clamp01(1f - nx * nx - ny * ny));
                            pixels[i].r = (byte)Mathf.Clamp(Mathf.RoundToInt((nx * 0.5f + 0.5f) * 255f), 0, 255);
                            pixels[i].g = (byte)Mathf.Clamp(Mathf.RoundToInt((ny * 0.5f + 0.5f) * 255f), 0, 255);
                            pixels[i].b = (byte)Mathf.Clamp(Mathf.RoundToInt((nz * 0.5f + 0.5f) * 255f), 0, 255);
                            pixels[i].a = 255;
                        }
                        readable.SetPixels32(pixels);
                        readable.Apply();
                    }
                    png = readable.EncodeToPNG();
                    SaveDiskCache(diskKey, png, false);
                }
                finally
                {
                    RenderTexture.active = prev;
                    UnityEngine.Object.DestroyImmediate(readable);
                    RenderTexture.ReleaseTemporary(rt);
                }
            }

            string clean = SanitizeFileName(string.IsNullOrEmpty(hintName) ? "nrm" : hintName);
            string hash = ShortHash(png);
            string fileName = $"{clean}_{hash}.png";
            if (!Textures.ContainsKey(fileName))
            {
                Textures[fileName] = png;
                HasPartialAlpha[fileName] = false;
            }
            _cache[key] = fileName;
            return fileName;
        }

        private static byte[] EncodeTextureToPng(Texture src, Texture alphaMask, int maxSide, out bool hasPartialAlpha,
                                                 int alphaMaskMode = 2, float alphaMaskScale = 1f, float alphaMaskValue = 0f)
        {
            hasPartialAlpha = false;
            int w = Mathf.Max(1, src.width);
            int h = Mathf.Max(1, src.height);
            if (Mathf.Max(w, h) > maxSide)
            {
                float s = (float)maxSide / Mathf.Max(w, h);
                w = Mathf.Max(1, Mathf.RoundToInt(w * s));
                h = Mathf.Max(1, Mathf.RoundToInt(h * s));
            }

            // Lossless fast path 1: disk cache across exports / domain reloads
            string diskKey = BuildAssetDiskKey("tex", src, alphaMask, maxSide, alphaMaskMode, alphaMaskScale, alphaMaskValue);
            if (TryLoadDiskCache(diskKey, out byte[] cachedPng, out bool cachedPartial))
            {
                hasPartialAlpha = cachedPartial;
                return cachedPng;
            }

            // Lossless fast path 2: raw opaque Default PNG passthrough (zero GPU blit / EncodeToPNG!)
            if (alphaMask == null && TryCopyRawOpaquePng(src, w, h, out byte[] rawPng))
            {
                hasPartialAlpha = false;
                SaveDiskCache(diskKey, rawPng, false);
                return rawPng;
            }

            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Texture2D readable = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                readable.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                readable.Apply();

                Color32[] pixels = readable.GetPixels32();
                if (alphaMask != null && alphaMaskMode > 0)
                {
                    Color32[] maskPixels = ReadLinearPixels(alphaMask, w, h);
                    if (maskPixels != null)
                    {
                        for (int i = 0; i < pixels.Length; i++)
                        {
                            float m = Mathf.Clamp01((maskPixels[i].r / 255f) * alphaMaskScale + alphaMaskValue);
                            float a = pixels[i].a / 255f;
                            float outA = alphaMaskMode == 1 ? m
                                       : alphaMaskMode == 2 ? (a * m)
                                       : alphaMaskMode == 3 ? Mathf.Clamp01(a + m)
                                       : Mathf.Clamp01(a - m);
                            pixels[i].a = (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255);
                        }
                        readable.SetPixels32(pixels);
                        readable.Apply();
                    }
                }

                int semiCount = 0;
                int step = Mathf.Max(1, pixels.Length / 16384);
                int sampled = 0;
                for (int i = 0; i < pixels.Length; i += step)
                {
                    sampled++;
                    byte a = pixels[i].a;
                    if (a > 8 && a < 247) semiCount++;
                }
                hasPartialAlpha = sampled > 0 && (semiCount * 200 > sampled); // > 0.5% semi-transparent pixels

                byte[] encoded = readable.EncodeToPNG();
                SaveDiskCache(diskKey, encoded, hasPartialAlpha);
                return encoded;
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(readable);
            }
        }

        private static string SanitizeFileName(string name)
        {
            var sb = new StringBuilder(name.Length);
            foreach (char c in name)
            {
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
                    sb.Append(c);
                else if (c == ' ' || c == '.')
                    sb.Append('_');
            }
            string s = sb.ToString().Trim('_');
            if (string.IsNullOrEmpty(s)) s = "mat";
            if (s.Length > 40) s = s.Substring(0, 40);
            return s;
        }

        private static string ShortHash(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(data);
                return $"{h[0]:x2}{h[1]:x2}{h[2]:x2}{h[3]:x2}";
            }
        }
    }

    internal static class AnyModelMaterialExtractor
    {
        public static ExtractedMaterial Extract(Material mat, AnyModelTextureBank bank, bool exportShaderSettings)
        {
            var em = new ExtractedMaterial();
            if (mat == null)
            {
                em.AlbedoFileName = bank.ExportTexture(null, null, Color.white, "default");
                return em;
            }

            bool hasLilProps = mat.HasProperty("_lilToonVersion")
                               || (mat.HasProperty("_UseShadow") && mat.HasProperty("_ShadowBorder"))
                               || (mat.HasProperty("_AsUnlit") && mat.HasProperty("_LightMinLimit"));
            bool hasPoiProps = !hasLilProps && (mat.HasProperty("_LightingShadowColor")
                               || mat.HasProperty("_EnableRimLighting")
                               || mat.HasProperty("_MatcapEnable")
                               || mat.HasProperty("_EnableOutlines")
                               || mat.HasProperty("_RimLightEnable"));
            bool hasMToonProps = !hasLilProps && !hasPoiProps
                                 && mat.HasProperty("_ShadeColor") && mat.HasProperty("_ShadeShift");

            em.ShaderKind = hasLilProps ? "liltoon" : hasPoiProps ? "poiyomi" : hasMToonProps ? "mtoon" : "standard";

            Texture mainTex = GetTex(mat, "_MainTex", "_BaseMap");
            Texture alphaMask = GetTex(mat, "_AlphaMask", "_ClippingMask");
            int alphaMaskMode = mat.HasProperty("_AlphaMaskMode")
                ? Mathf.RoundToInt(mat.GetFloat("_AlphaMaskMode"))
                : (alphaMask != null ? 2 : 0);
            float alphaMaskScale = GetFloat(mat, 1f, "_AlphaMaskScale");
            float alphaMaskValue = GetFloat(mat, 0f, "_AlphaMaskValue");
            Color baseCol = GetColor(mat, Color.white, "_Color", "_BaseColor");

            em.AlbedoFileName = bank.ExportTexture(mainTex, alphaMask, baseCol, mat.name, alphaMaskMode, alphaMaskScale, alphaMaskValue);
            em.BaseColor = mainTex != null ? baseCol : Color.white;

            if (!exportShaderSettings)
                return em;

            // Cull & Alpha / Blend — read real Unity material properties, RenderType tag, GPU blend state, and keywords
            int defaultCull = 2; // Unity's default Cull is Back (2) when unspecified
            em.Cull = Mathf.Clamp(Mathf.RoundToInt(GetFloat(mat, defaultCull, "_Cull", "_CullMode", "_CullModeForward")), 0, 2);
            em.Cutoff = Mathf.Clamp(GetFloat(mat, 0.1f, "_Cutoff", "_AlphaCutoff"), 0f, 0.98f);

            bool hasRealAlpha = (bank.HasPartialAlpha.TryGetValue(em.AlbedoFileName, out bool pa) && pa) || baseCol.a < 0.98f;
            string renderType = mat.GetTag("RenderType", false, "");
            int lilTransMode = mat.HasProperty("_TransparentMode") ? Mathf.RoundToInt(mat.GetFloat("_TransparentMode")) : -1;
            int stdMode = mat.HasProperty("_Mode") ? Mathf.RoundToInt(mat.GetFloat("_Mode")) : -1;
            int urpSurface = mat.HasProperty("_Surface") ? Mathf.RoundToInt(mat.GetFloat("_Surface")) : -1;
            int mtoonBlend = mat.HasProperty("_BlendMode") ? Mathf.RoundToInt(mat.GetFloat("_BlendMode")) : -1;
            bool hasSrcDst = mat.HasProperty("_SrcBlend") && mat.HasProperty("_DstBlend");
            int dstBlend = hasSrcDst ? Mathf.RoundToInt(mat.GetFloat("_DstBlend")) : 0;
            bool zWriteOff = mat.HasProperty("_ZWrite") && mat.GetFloat("_ZWrite") < 0.5f;
            bool alphaClip = (mat.HasProperty("_AlphaClip") && mat.GetFloat("_AlphaClip") > 0.5f)
                             || mat.IsKeywordEnabled("_ALPHATEST_ON");
            bool alphaBlendKw = mat.IsKeywordEnabled("_ALPHABLEND_ON")
                                || mat.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON")
                                || mat.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT");

            bool gpuOpaque = hasSrcDst && dstBlend == 0 && !zWriteOff;
            bool isTransparent = !gpuOpaque && (
                                 (lilTransMode >= 2)
                                 || (stdMode >= 2)
                                 || (urpSurface == 1)
                                 || (mtoonBlend >= 2)
                                 || alphaBlendKw
                                 || renderType.Equals("Transparent", StringComparison.OrdinalIgnoreCase)
                                 || renderType.Equals("Fade", StringComparison.OrdinalIgnoreCase)
                                 || (hasSrcDst && dstBlend != 0 && (zWriteOff || mat.renderQueue >= 2900 || hasRealAlpha))
                                 || (hasRealAlpha && mat.renderQueue >= 2900));
            bool isCutout = !isTransparent && (
                                lilTransMode == 1
                                || stdMode == 1
                                || mtoonBlend == 1
                                || alphaClip
                                || renderType.Equals("TransparentCutout", StringComparison.OrdinalIgnoreCase)
                                || (mat.renderQueue >= 2450 && mat.renderQueue < 2900));
            em.Blend = isTransparent ? "transparent" : (isCutout ? "cutout" : "opaque");
            if (em.Blend == "opaque") em.Cutoff = 0.05f;
            if (em.Blend == "transparent") em.Cutoff = Mathf.Min(em.Cutoff, 0.01f);

            // Normal Map (shared across lilToon / Poiyomi / MToon / Standard / URP / custom shaders)
            bool bumpAllowed = (!mat.HasProperty("_UseBumpMap") || mat.GetFloat("_UseBumpMap") > 0.5f)
                               && (!mat.HasProperty("_BumpMapEnabled") || mat.GetFloat("_BumpMapEnabled") > 0.5f);
            if (bumpAllowed)
            {
                Texture bumpTex = GetTexWithST(mat, out Vector4 bumpST, "_BumpMap", "_NormalMap", "_DetailNormalMap");
                if (bumpTex != null)
                {
                    em.BumpMapFileName = bank.ExportNormalMap(bumpTex, mat.name + "_nrm");
                    em.BumpScale = Mathf.Clamp(GetFloat(mat, 1f, "_BumpScale", "_NormalScale"), 0f, 3f);
                    em.BumpMapST = bumpST;
                }
            }

            if (hasLilProps)
            {
                ExtractLilToon(mat, bank, em);
            }
            else if (hasPoiProps)
            {
                ExtractPoiyomi(mat, bank, em);
            }
            else if (hasMToonProps)
            {
                ExtractMToon(mat, bank, em);
            }
            else
            {
                ExtractStandard(mat, bank, em);
            }

            return em;
        }

        private static bool HasOutlinePass(Material mat)
        {
            if (mat == null) return false;
            int count = mat.passCount;
            for (int i = 0; i < count; i++)
            {
                string pn = mat.GetPassName(i);
                if (!string.IsNullOrEmpty(pn)
                    && pn.IndexOf("OUTLINE", StringComparison.OrdinalIgnoreCase) >= 0
                    && mat.GetShaderPassEnabled(pn))
                {
                    return true;
                }
            }
            return false;
        }

        private static void ExtractLilToon(Material mat, AnyModelTextureBank bank, ExtractedMaterial em)
        {
            // Toon Shadow (1st + 2nd + ShadowColorTex)
            em.ShadowEnabled = GetFloat(mat, 0f, "_UseShadow") > 0.5f;
            if (em.ShadowEnabled)
            {
                Color sh1 = GetColor(mat, new Color(0.82f, 0.76f, 0.85f, 1f), "_ShadowColor");
                em.ShadowColor = sh1;
                em.ShadowBorder = Mathf.Clamp01(GetFloat(mat, 0.5f, "_ShadowBorder"));
                em.ShadowBlur = Mathf.Clamp(GetFloat(mat, 0.1f, "_ShadowBlur"), 0.01f, 1f);
                em.ShadowStrength = Mathf.Clamp01(GetFloat(mat, 1f, "_ShadowStrength") * sh1.a);
                em.ShadowNormalStrength = Mathf.Clamp01(GetFloat(mat, 1f, "_ShadowNormalStrength"));
                em.Shadow2ndNormalStrength = Mathf.Clamp01(GetFloat(mat, 1f, "_Shadow2ndNormalStrength"));
                Texture shTex = GetTex(mat, "_ShadowColorTex");
                if (shTex != null)
                    em.ShadowColorTexFileName = bank.ExportTexture(shTex, null, Color.white, mat.name + "_sh");

                Color sh2 = GetColor(mat, new Color(0f, 0f, 0f, 0f), "_Shadow2ndColor");
                if (sh2.a > 0.01f)
                {
                    em.Shadow2ndEnabled = true;
                    em.Shadow2ndColor = sh2;
                    em.Shadow2ndBorder = Mathf.Clamp01(GetFloat(mat, 0.25f, "_Shadow2ndBorder"));
                    em.Shadow2ndBlur = Mathf.Clamp(GetFloat(mat, 0.15f, "_Shadow2ndBlur"), 0.01f, 1f);
                    em.Shadow2ndStrength = Mathf.Clamp01(sh2.a * GetFloat(mat, 1f, "_ShadowStrength"));
                }
            }

            // Backface Color
            if (mat.HasProperty("_BackfaceColor"))
            {
                Color bf = mat.GetColor("_BackfaceColor");
                if (bf.a > 0.01f && (Mathf.Abs(bf.r - 1f) > 0.02f || Mathf.Abs(bf.g - 1f) > 0.02f || Mathf.Abs(bf.b - 1f) > 0.02f))
                {
                    em.HasBackfaceColor = true;
                    em.BackfaceColor = bf;
                }
            }

            // Backlight
            em.BacklightEnabled = GetFloat(mat, 0f, "_UseBacklight") > 0.5f;
            if (em.BacklightEnabled)
            {
                Color bl = GetColor(mat, new Color(1f, 0.96f, 0.92f, 1f), "_BacklightColor");
                em.BacklightColor = bl;
                em.BacklightBorder = Mathf.Clamp01(GetFloat(mat, 0.35f, "_BacklightBorder"));
                em.BacklightBlur = Mathf.Clamp(GetFloat(mat, 0.35f, "_BacklightBlur"), 0.01f, 1f);
                em.BacklightStrength = Mathf.Clamp(bl.a * 0.7f, 0f, 2f);
                em.BacklightMainStrength = Mathf.Clamp01(GetFloat(mat, 0f, "_BacklightMainStrength"));
            }

            // Rim Light (+ BlendMode & ShadowMask)
            em.RimEnabled = GetFloat(mat, 0f, "_UseRim") > 0.5f;
            if (em.RimEnabled)
            {
                Color rc = GetColor(mat, Color.white, "_RimColor");
                em.RimColor = rc;
                em.RimBorder = Mathf.Clamp01(GetFloat(mat, 0.5f, "_RimBorder"));
                em.RimBlur = Mathf.Clamp(GetFloat(mat, 0.25f, "_RimBlur"), 0.01f, 1f);
                em.RimPower = Mathf.Clamp(GetFloat(mat, 3.0f, "_RimFresnelPower"), 0.25f, 16f);
                em.RimStrength = Mathf.Clamp(rc.a * 0.85f, 0f, 2f);
                int rb = Mathf.RoundToInt(GetFloat(mat, 1f, "_RimBlendMode"));
                em.RimBlendMode = rb == 1 ? 0 : rb == 3 ? 1 : rb == 2 ? 2 : 3;
                em.RimShadowMask = Mathf.Clamp01(GetFloat(mat, 0f, "_RimShadowMask"));
                em.RimMainStrength = Mathf.Clamp01(GetFloat(mat, 0f, "_RimMainStrength"));
                em.RimEnableLighting = Mathf.Clamp01(GetFloat(mat, 1f, "_RimEnableLighting"));
                em.RimDirStrength = Mathf.Clamp01(GetFloat(mat, 0f, "_RimDirStrength"));
                em.RimDirRange = Mathf.Clamp(GetFloat(mat, 0f, "_RimDirRange"), -1f, 2f);
                em.RimIndirRange = Mathf.Clamp(GetFloat(mat, 0f, "_RimIndirRange"), -1f, 2f);
                em.RimIndirBorder = Mathf.Clamp01(GetFloat(mat, 0.5f, "_RimIndirBorder"));
                em.RimIndirBlur = Mathf.Clamp(GetFloat(mat, 0.1f, "_RimIndirBlur"), 0.01f, 1f);
                em.RimIndirColor = GetColor(mat, Color.white, "_RimIndirColor");
            }

            // Rim Shade (darkens silhouette edges for 3D anime depth!)
            em.RimShadeEnabled = GetFloat(mat, 0f, "_UseRimShade") > 0.5f;
            if (em.RimShadeEnabled)
            {
                Color rsc = GetColor(mat, new Color(0.5f, 0.5f, 0.5f, 1f), "_RimShadeColor");
                em.RimShadeColor = rsc;
                em.RimShadeBorder = Mathf.Clamp01(GetFloat(mat, 0.5f, "_RimShadeBorder"));
                em.RimShadeBlur = Mathf.Clamp(GetFloat(mat, 1.0f, "_RimShadeBlur"), 0.01f, 1f);
                em.RimShadePower = Mathf.Clamp(GetFloat(mat, 1.0f, "_RimShadeFresnelPower"), 0.25f, 16f);
                em.RimShadeStrength = Mathf.Clamp01(rsc.a);
            }

            // MatCap 1st + Mask + MainStrength + ShadowMask + ST
            Texture mcTex = GetTexWithST(mat, out Vector4 mcST, "_MatCapTex");
            em.MatcapEnabled = GetFloat(mat, 0f, "_UseMatCap") > 0.5f && mcTex != null;
            if (em.MatcapEnabled)
            {
                float mcLod = GetFloat(mat, 0f, "_MatCapLod");
                em.MatcapFileName = bank.ExportMatcapTexture(mcTex, mcLod, mat.name + "_mc");
                em.MatcapST = mcST;
                Texture mcMask = GetTex(mat, "_MatCapBlendMask");
                if (mcMask != null)
                    em.MatcapMaskFileName = bank.ExportTexture(mcMask, null, Color.white, mat.name + "_mcmask");
                Color mcCol = GetColor(mat, Color.white, "_MatCapColor");
                em.MatcapColor = mcCol;
                em.MatcapStrength = Mathf.Clamp(GetFloat(mat, 1f, "_MatCapBlend") * mcCol.a, 0f, 2f);
                int lilMode = Mathf.RoundToInt(GetFloat(mat, 1f, "_MatCapBlendMode"));
                em.MatcapMode = lilMode == 1 ? 0 : lilMode == 3 ? 1 : lilMode == 2 ? 2 : 3;
                em.MatcapMainStrength = Mathf.Clamp01(GetFloat(mat, 0f, "_MatCapMainStrength"));
                em.MatcapShadowMask = Mathf.Clamp01(GetFloat(mat, 0f, "_MatCapShadowMask"));
                em.MatcapEnableLighting = Mathf.Clamp01(GetFloat(mat, 1f, "_MatCapEnableLighting"));
                em.MatcapNormalStrength = Mathf.Clamp01(GetFloat(mat, 1f, "_MatCapNormalStrength"));
                if (GetFloat(mat, 0f, "_MatCapCustomNormal") > 0.5f)
                {
                    Texture mcBump = GetTexWithST(mat, out Vector4 mcBumpST, "_MatCapBumpMap");
                    if (mcBump != null)
                    {
                        em.MatcapBumpMapFileName = bank.ExportNormalMap(mcBump, mat.name + "_mcnrm");
                        em.MatcapBumpScale = Mathf.Clamp(GetFloat(mat, 1f, "_MatCapBumpScale"), 0f, 3f);
                        em.MatcapBumpMapST = mcBumpST;
                    }
                }
            }

            // MatCap 2nd + Mask + ST
            Texture mc2Tex = GetTexWithST(mat, out Vector4 mc2ST, "_MatCap2ndTex");
            em.Matcap2ndEnabled = GetFloat(mat, 0f, "_UseMatCap2nd") > 0.5f && mc2Tex != null;
            if (em.Matcap2ndEnabled)
            {
                float mc2Lod = GetFloat(mat, 0f, "_MatCap2ndLod");
                em.Matcap2ndFileName = bank.ExportMatcapTexture(mc2Tex, mc2Lod, mat.name + "_mc2");
                em.Matcap2ndST = mc2ST;
                Texture mc2Mask = GetTex(mat, "_MatCap2ndBlendMask");
                if (mc2Mask != null)
                    em.Matcap2ndMaskFileName = bank.ExportTexture(mc2Mask, null, Color.white, mat.name + "_mc2mask");
                Color mc2Col = GetColor(mat, Color.white, "_MatCap2ndColor");
                em.Matcap2ndColor = mc2Col;
                em.Matcap2ndStrength = Mathf.Clamp(GetFloat(mat, 1f, "_MatCap2ndBlend") * mc2Col.a, 0f, 2f);
                int lilMode2 = Mathf.RoundToInt(GetFloat(mat, 1f, "_MatCap2ndBlendMode"));
                em.Matcap2ndMode = lilMode2 == 1 ? 0 : lilMode2 == 3 ? 1 : lilMode2 == 2 ? 2 : 3;
                em.Matcap2ndMainStrength = Mathf.Clamp01(GetFloat(mat, 0f, "_MatCap2ndMainStrength"));
                em.Matcap2ndShadowMask = Mathf.Clamp01(GetFloat(mat, 0f, "_MatCap2ndShadowMask"));
                em.Matcap2ndEnableLighting = Mathf.Clamp01(GetFloat(mat, 1f, "_MatCap2ndEnableLighting"));
                em.Matcap2ndNormalStrength = Mathf.Clamp01(GetFloat(mat, 1f, "_MatCap2ndNormalStrength"));
            }

            // Emission (+ bake _EmissionBlendMask into EmissionMap)
            em.EmissionEnabled = GetFloat(mat, 0f, "_UseEmission") > 0.5f;
            if (em.EmissionEnabled)
            {
                Color ec = GetColor(mat, Color.white, "_EmissionColor");
                float maxComp = Mathf.Max(1f, Mathf.Max(ec.r, Mathf.Max(ec.g, ec.b)));
                em.EmissionColor = new Color(ec.r / maxComp, ec.g / maxComp, ec.b / maxComp, 1f);
                em.EmissionStrength = Mathf.Clamp(maxComp, 0f, 4f);
                em.EmissionMainStrength = Mathf.Clamp01(GetFloat(mat, 0f, "_EmissionMainStrength"));
                em.EmissionOpacity = Mathf.Clamp01(ec.a * GetFloat(mat, 1f, "_EmissionBlend"));
                em.EmissionBlendMode = Mathf.Clamp(Mathf.RoundToInt(GetFloat(mat, 1f, "_EmissionBlendMode")), 0, 3);
                em.EmissionLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Texture emTex = GetTex(mat, "_EmissionMap");
                Texture emMask = GetTex(mat, "_EmissionBlendMask");
                if (emTex != null)
                    em.EmissionFileName = bank.ExportTexture(emTex, emMask, Color.white, mat.name + "_em", emMask != null ? 2 : 0);
                else if (emMask != null)
                    em.EmissionFileName = bank.ExportTexture(emMask, null, Color.white, mat.name + "_em");
            }

            // Reflection / Specular + Packed PBR/Mask Texture (_MetallicGlossMap, _SmoothnessTex, _ShadowStrengthMask, _RimColorTex)
            em.ReflectionEnabled = GetFloat(mat, 0f, "_UseReflection") > 0.5f;
            if (em.ReflectionEnabled)
            {
                em.ApplyReflection = GetFloat(mat, 1f, "_ApplyReflection") > 0.5f;
                em.ApplySpecular = GetFloat(mat, 1f, "_ApplySpecular") > 0.5f;
                em.Metallic = Mathf.Clamp01(GetFloat(mat, 0f, "_Metallic"));
                em.Smoothness = Mathf.Clamp01(GetFloat(mat, 0.5f, "_Smoothness"));
                em.Reflectance = Mathf.Clamp01(GetFloat(mat, 0.04f, "_Reflectance"));
                int rbm = Mathf.RoundToInt(GetFloat(mat, 1f, "_ReflectionBlendMode"));
                em.ReflectionBlendMode = rbm == 1 ? 0 : rbm == 3 ? 1 : rbm == 2 ? 2 : 3;
                em.SpecularToon = GetFloat(mat, 0f, "_SpecularToon") > 0.5f;
                em.SpecularBorder = Mathf.Clamp01(GetFloat(mat, 0.5f, "_SpecularBorder"));
                em.SpecularBlur = Mathf.Clamp(GetFloat(mat, 0f, "_SpecularBlur"), 0f, 1f);
                em.AnisoEnabled = GetFloat(mat, 0f, "_UseAnisotropy") > 0.5f && GetFloat(mat, 0f, "_Anisotropy2Reflection") > 0.5f;
                if (em.AnisoEnabled)
                {
                    em.AnisoScale = Mathf.Clamp(GetFloat(mat, 1f, "_AnisotropyScale"), -1f, 1f);
                    em.AnisoTangentWidth = Mathf.Clamp(GetFloat(mat, 1f, "_AnisotropyTangentWidth"), 0.05f, 16f);
                    em.AnisoBitangentWidth = Mathf.Clamp(GetFloat(mat, 1f, "_AnisotropyBitangentWidth"), 0.05f, 16f);
                    em.AnisoSpecularStrength = Mathf.Clamp(GetFloat(mat, 1f, "_AnisotropySpecularStrength"), 0f, 4f);
                    em.AnisoShift = Mathf.Clamp(GetFloat(mat, 0f, "_AnisotropyShift"), -2f, 2f);
                }
                em.ReflectionColor = GetColor(mat, Color.white, "_ReflectionColor");
                Texture reflColTex = GetTexWithST(mat, out Vector4 reflST, "_ReflectionColorTex");
                if (reflColTex != null)
                {
                    em.ReflectionColorTexFileName = bank.ExportTexture(reflColTex, null, Color.white, mat.name + "_refl");
                    em.ReflectionTexST = reflST;
                }
                em.ReflectionNormalStrength = Mathf.Clamp01(GetFloat(mat, 1f, "_ReflectionNormalStrength"));
                em.SpecularNormalStrength = Mathf.Clamp01(GetFloat(mat, 1f, "_SpecularNormalStrength"));
                em.GsaaStrength = Mathf.Clamp01(GetFloat(mat, 0f, "_GSAAStrength"));
                em.ReflectionCubeOverride = GetFloat(mat, 0f, "_ReflectionCubeOverride") > 0.5f;
                if (em.ReflectionCubeOverride)
                {
                    em.ReflectionCubeColor = GetColor(mat, Color.white, "_ReflectionCubeColor");
                    em.ReflectionCubeEnableLighting = Mathf.Clamp01(GetFloat(mat, 1f, "_ReflectionCubeEnableLighting"));
                    Texture cubeRaw = GetTex(mat, "_ReflectionCubeTex");
                    if (cubeRaw is Cubemap cube)
                        em.ReflectionCubeTexFileName = bank.ExportCubemapAsMatcap(cube, mat.name + "_rcube", 1f);
                    else if (cubeRaw != null)
                        em.ReflectionCubeTexFileName = bank.ExportTexture(cubeRaw, null, Color.white, mat.name + "_rcube");
                }
            }
            Texture metMap = em.ReflectionEnabled ? GetTex(mat, "_MetallicGlossMap") : null;
            Texture smMap = em.ReflectionEnabled ? GetTex(mat, "_SmoothnessTex") : null;
            Texture shMask = em.ShadowEnabled ? GetTex(mat, "_ShadowStrengthMask") : null;
            Texture rimTex = em.RimEnabled ? GetTex(mat, "_RimColorTex") : null;
            if (metMap != null || smMap != null || shMask != null || rimTex != null)
            {
                em.PackedMaskFileName = bank.ExportPackedPbrMask(
                    metMap, smMap, shMask, rimTex,
                    em.ReflectionEnabled ? em.Metallic : 0f,
                    em.ReflectionEnabled ? em.Smoothness : 0.5f,
                    mat.name + "_pbr");
            }

            em.AsUnlit = Mathf.Clamp01(GetFloat(mat, 0f, "_AsUnlit"));
            em.LightMinLimit = Mathf.Clamp(GetFloat(mat, 0.05f, "_LightMinLimit"), 0f, 1f);

            // Transparent layer alpha flags (critical for iridescent glass/vinyl matcaps like K02!)
            em.MatcapApplyTransparency = !mat.HasProperty("_MatCapApplyTransparency") || mat.GetFloat("_MatCapApplyTransparency") > 0.5f;
            em.Matcap2ndApplyTransparency = !mat.HasProperty("_MatCap2ndApplyTransparency") || mat.GetFloat("_MatCap2ndApplyTransparency") > 0.5f;
            em.RimApplyTransparency = !mat.HasProperty("_RimApplyTransparency") || mat.GetFloat("_RimApplyTransparency") > 0.5f;
            em.ReflectionApplyTransparency = !mat.HasProperty("_ReflectionApplyTransparency") || mat.GetFloat("_ReflectionApplyTransparency") > 0.5f;

            // Dissolve (lilToon spawn/despawn shader — export even when resting at progress < 0 so animations can drive it!)
            Texture disTex = GetTex(mat, "_DissolveMask");
            if (disTex != null)
            {
                em.DissolveMaskFileName = bank.ExportMaskTexture(disTex, 0, false, mat.name + "_dmask");
                em.DissolveParams = mat.HasProperty("_DissolveParams") ? mat.GetVector("_DissolveParams") : new Vector4(0f, 0f, -0.1f, 0.05f);
                em.DissolveColor = GetColor(mat, Color.white, "_DissolveColor");
            }
            if (mat.HasProperty("_MainTexHSVG"))
                em.MainTexHSVG = mat.GetVector("_MainTexHSVG");
            Texture adjMask = GetTex(mat, "_MainColorAdjustMask");
            if (adjMask != null)
                em.MainColorAdjustMaskFileName = bank.ExportMaskTexture(adjMask, 0, false, mat.name + "_adjmask");

            // Outline — check real shader pass instead of shader name substring; disable when _UseOutline explicitly exists and is 0 on non-multi shaders
            bool hasOutlinePass = HasOutlinePass(mat) || (mat.HasProperty("_UseOutline") && mat.GetFloat("_UseOutline") > 0.5f);
            float outW = GetFloat(mat, 0f, "_OutlineWidth");
            em.OutlineEnabled = hasOutlinePass && outW > 0.001f;
            if (em.OutlineEnabled)
            {
                em.OutlineColor = GetColor(mat, Color.black, "_OutlineColor");
                em.OutlineWidth = Mathf.Clamp(outW * 10f, 0.05f, 4f);
                em.OutlineFixWidth = Mathf.Clamp01(GetFloat(mat, 0.5f, "_OutlineFixWidth"));
                Texture outMask = GetTex(mat, "_OutlineWidthMask");
                if (outMask != null)
                    em.OutlineWidthMaskFileName = bank.ExportMaskTexture(outMask, 0, false, mat.name + "_outmask");
            }
        }

        private static void ExtractPoiyomi(Material mat, AnyModelTextureBank bank, ExtractedMaterial em)
        {
            // Toon Shadow
            em.ShadowEnabled = true;
            em.ShadowColor = GetColor(mat, new Color(0.80f, 0.76f, 0.84f, 1f), "_LightingShadowColor", "_ShadowTint", "_1st_ShadeColor", "_ShadowColor");
            em.ShadowBorder = Mathf.Clamp01(0.5f + GetFloat(mat, 0f, "_ShadingOffset", "_ShadowOffset") * 0.5f);
            em.ShadowBlur = Mathf.Clamp(1f - GetFloat(mat, 0.85f, "_ShadingSharpness", "_ShadowSharpness"), 0.02f, 1f);
            em.ShadowStrength = Mathf.Clamp01(GetFloat(mat, 0.65f, "_ShadowStrength", "_ShadowOpacity"));

            // Rim Light
            em.RimEnabled = GetFloat(mat, 0f, "_RimLightEnable", "_EnableRimLighting") > 0.5f;
            if (em.RimEnabled)
            {
                em.RimColor = GetColor(mat, Color.white, "_RimLightColor", "_RimColor");
                em.RimBorder = Mathf.Clamp01(1f - GetFloat(mat, 0.45f, "_RimWidth"));
                em.RimBlur = Mathf.Clamp(1f - GetFloat(mat, 0.7f, "_RimSharpness"), 0.02f, 1f);
                em.RimPower = 3.0f;
                em.RimStrength = Mathf.Clamp(GetFloat(mat, 0.6f, "_RimBrighten", "_RimStrength"), 0f, 2f);
            }

            // MatCap
            Texture mcTex = GetTex(mat, "_Matcap", "_MatcapTex", "_MatCapTex");
            em.MatcapEnabled = GetFloat(mat, 0f, "_MatcapEnable", "_EnableMatcap") > 0.5f && mcTex != null;
            if (em.MatcapEnabled)
            {
                float mcLod = GetFloat(mat, 0f, "_MatCapLod");
                em.MatcapFileName = bank.ExportMatcapTexture(mcTex, mcLod, mat.name + "_mc");
                Texture mcMask = GetTex(mat, "_MatcapMask", "_MatCapBlendMask");
                if (mcMask != null)
                    em.MatcapMaskFileName = bank.ExportTexture(mcMask, null, Color.white, mat.name + "_mcmask");
                em.MatcapColor = GetColor(mat, Color.white, "_MatcapColor");
                float add = GetFloat(mat, 0f, "_MatcapAdd");
                float mul = GetFloat(mat, 0f, "_MatcapMultiply");
                float rep = GetFloat(mat, 0f, "_MatcapReplace");
                if (mul > add && mul > rep) { em.MatcapMode = 1; em.MatcapStrength = Mathf.Clamp(mul, 0f, 2f); }
                else if (rep > add) { em.MatcapMode = 3; em.MatcapStrength = Mathf.Clamp(rep, 0f, 2f); }
                else { em.MatcapMode = 0; em.MatcapStrength = Mathf.Clamp(add > 0.001f ? add : 0.5f, 0f, 2f); }
            }

            // CubeMap (Poiyomi 8/9 _CubemapBlendType: 0=Replace, 1=Multiply, 2=Add; legacy fallback _CubeMapReplace/_Multiply/_Add)
            bool cubeOn = GetFloat(mat, 0f, "_CubeMapEnabled") > 0.5f;
            if (cubeOn && GetTex(mat, "_CubeMap") is Cubemap cubeTex)
            {
                float cInt = GetFloat(mat, 1f, "_CubeMapIntensity");
                string cubeMc = bank.ExportCubemapAsMatcap(cubeTex, mat.name + "_cube", cInt);
                if (!string.IsNullOrEmpty(cubeMc))
                {
                    Color cubeCol = GetColor(mat, Color.white, "_CubeMapColor");
                    float cBlend = Mathf.Clamp01(GetFloat(mat, 1f, "_CubeMapBlendAmount"));
                    float cLightMask = Mathf.Clamp01(GetFloat(mat, 0f, "_CubeMapLightMask"));
                    int cMode;
                    float cStr;
                    if (mat.HasProperty("_CubemapBlendType"))
                    {
                        int bt = Mathf.RoundToInt(mat.GetFloat("_CubemapBlendType"));
                        cMode = bt == 0 ? 3 : bt == 1 ? 1 : 0; // Replace=3, Multiply=1, Add=0
                        cStr = Mathf.Clamp(cBlend, 0f, 2f);
                    }
                    else if (mat.HasProperty("_CubeMapReplace") || mat.HasProperty("_CubeMapMultiply") || mat.HasProperty("_CubeMapAdd"))
                    {
                        float cAdd = GetFloat(mat, 0f, "_CubeMapAdd");
                        float cMul = GetFloat(mat, 0f, "_CubeMapMultiply");
                        float cRep = GetFloat(mat, 0f, "_CubeMapReplace");
                        cMode = cRep >= cMul && cRep >= cAdd && cRep > 0.01f ? 3
                              : cMul >= cAdd && cMul > 0.01f ? 1 : 0;
                        cStr = Mathf.Clamp((cMode == 3 ? cRep : cMode == 1 ? cMul : (cAdd > 0.01f ? cAdd : 1f)) * cBlend, 0f, 2f);
                    }
                    else
                    {
                        // Locked Poiyomi default when _CubemapBlendType was stripped as constant 0 (Replace)
                        cMode = 3;
                        cStr = Mathf.Clamp(cBlend, 0f, 2f);
                    }
                    Texture cubeMask = GetTex(mat, "_CubeMapMask");
                    int maskCh = Mathf.RoundToInt(GetFloat(mat, 0f, "_CubeMapMaskChannel"));
                    bool maskInv = GetFloat(mat, 0f, "_CubeMapMaskInvert") > 0.5f;
                    string cubeMaskFn = cubeMask != null ? bank.ExportMaskTexture(cubeMask, maskCh, maskInv, mat.name + "_cubemask") : "";

                    if (!em.MatcapEnabled)
                    {
                        em.MatcapEnabled = true;
                        em.MatcapFileName = cubeMc;
                        em.MatcapMaskFileName = cubeMaskFn;
                        em.MatcapColor = cubeCol;
                        em.MatcapMode = cMode;
                        em.MatcapStrength = cStr;
                        em.MatcapShadowMask = cLightMask;
                    }
                    else if (!em.Matcap2ndEnabled)
                    {
                        em.Matcap2ndEnabled = true;
                        em.Matcap2ndFileName = cubeMc;
                        em.Matcap2ndMaskFileName = cubeMaskFn;
                        em.Matcap2ndColor = cubeCol;
                        em.Matcap2ndMode = cMode;
                        em.Matcap2ndStrength = cStr;
                        em.Matcap2ndShadowMask = cLightMask;
                    }
                }
            }

            // Emission (respect _EmissionStrength, _EmissionBaseColorAsMap, and _EmissionMask so eyes don't blow out white!)
            float emStr = GetFloat(mat, 0f, "_EmissionStrength");
            em.EmissionEnabled = GetFloat(mat, 0f, "_EmissionEnabled", "_EnableEmission") > 0.5f && emStr > 0.001f;
            if (em.EmissionEnabled)
            {
                Color ec = GetColor(mat, Color.white, "_EmissionColor");
                float maxComp = Mathf.Max(1f, Mathf.Max(ec.r, Mathf.Max(ec.g, ec.b)));
                em.EmissionColor = new Color(ec.r / maxComp, ec.g / maxComp, ec.b / maxComp, 1f);
                em.EmissionStrength = Mathf.Clamp(emStr * maxComp, 0f, 4f);
                em.EmissionMainStrength = GetFloat(mat, 0f, "_EmissionBaseColorAsMap") > 0.5f ? 1f : 0f;
                em.EmissionOpacity = Mathf.Clamp01(ec.a);
                em.EmissionBlendMode = 1;
                em.EmissionLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Texture emTex = GetTex(mat, "_EmissionMap");
                Texture emMask = GetTex(mat, "_EmissionMask");
                if (emTex != null)
                    em.EmissionFileName = bank.ExportTexture(emTex, emMask, Color.white, mat.name + "_em", emMask != null ? 2 : 0);
                else if (emMask != null)
                    em.EmissionFileName = bank.ExportTexture(emMask, null, Color.white, mat.name + "_em");
            }

/* AnyModel (c) 2026 devdipe — All Rights Reserved. Public viewing & official use only.
 * AI/LLM-assisted editing, refactoring, or rewriting without written permission is prohibited.
 */
            // Reflection / Specular (Poiyomi _EnableReflections / _ReflectionsEnable / _MochieBRDFEnable / _UseReflection)
            float poiMet = Mathf.Clamp01(GetFloat(mat, 0f, "_Metallic", "_MochieMetallic"));
            float poiSm = Mathf.Clamp01(mat.HasProperty("_MochieRoughness") ? (1f - mat.GetFloat("_MochieRoughness")) : GetFloat(mat, 0.5f, "_Smoothness", "_Glossiness"));
            Texture poiMetMap = GetTex(mat, "_MetallicMap", "_MetallicGlossMap", "_MochieMetallicMaps");
            bool reflOn = GetFloat(mat, 0f, "_UseReflection", "_EnableReflections", "_ReflectionsEnable", "_MochieBRDFEnable") > 0.5f
                          || (poiMet > 0.05f && !mat.IsKeywordEnabled("_GLOSSYREFLECTIONS_OFF"));
            em.ReflectionEnabled = reflOn;
            if (em.ReflectionEnabled)
            {
                em.ApplyReflection = true;
                em.ApplySpecular = true;
                em.Metallic = poiMet;
                em.Smoothness = poiSm;
                em.ReflectionColor = GetColor(mat, Color.white, "_ReflectionColor", "_MochieReflectionTint");
                if (poiMetMap != null)
                    em.PackedMaskFileName = bank.ExportPackedPbrMask(poiMetMap, null, null, null, poiMet > 0.01f ? poiMet : 0.8f, poiSm, mat.name + "_pbr");
            }

            // Outline — check real shader pass or toggle property
            bool hasOut = HasOutlinePass(mat) || GetFloat(mat, 0f, "_EnableOutlines", "_UseOutline") > 0.5f;
            float lw = GetFloat(mat, 0f, "_LineWidth", "_OutlineWidth");
            em.OutlineEnabled = hasOut && lw > 0.001f;
            if (em.OutlineEnabled)
            {
                em.OutlineColor = GetColor(mat, Color.black, "_LineColor", "_OutlineColor");
                em.OutlineWidth = Mathf.Clamp(lw * 2f, 0.1f, 4f);
            }
        }

        private static void ExtractMToon(Material mat, AnyModelTextureBank bank, ExtractedMaterial em)
        {
            em.ShadowEnabled = true;
            em.ShadowColor = GetColor(mat, new Color(0.8f, 0.78f, 0.85f, 1f), "_ShadeColor");
            em.ShadowBorder = Mathf.Clamp01(0.5f + GetFloat(mat, 0f, "_ShadeShift") * 0.5f);
            em.ShadowBlur = Mathf.Clamp(GetFloat(mat, 0.1f, "_ShadeToony") > 0.5f ? 0.08f : 0.35f, 0.02f, 1f);
            em.ShadowStrength = 0.75f;

            Color rc = GetColor(mat, Color.black, "_RimColor");
            if (rc.maxColorComponent > 0.02f)
            {
                em.RimEnabled = true;
                em.RimColor = rc;
                em.RimPower = Mathf.Clamp(GetFloat(mat, 3f, "_RimFresnelPower"), 0.5f, 16f);
                em.RimStrength = 0.6f;
            }

            Texture mc = GetTex(mat, "_SphereAdd");
            if (mc != null)
            {
                em.MatcapEnabled = true;
                em.MatcapFileName = bank.ExportTexture(mc, null, Color.white, mat.name + "_mc");
                em.MatcapMode = 0;
                em.MatcapStrength = 0.6f;
            }

            Color ec = GetColor(mat, Color.black, "_EmissionColor");
            if (ec.maxColorComponent > 0.02f)
            {
                em.EmissionEnabled = true;
                em.EmissionColor = ec;
                em.EmissionStrength = 1f;
                Texture emTex = GetTex(mat, "_EmissionMap");
                if (emTex != null) em.EmissionFileName = bank.ExportTexture(emTex, null, Color.white, mat.name + "_em");
            }

            int outMode = Mathf.RoundToInt(GetFloat(mat, 0f, "_OutlineWidthMode"));
            float outW = GetFloat(mat, 0f, "_OutlineWidth");
            if (outMode > 0 && outW > 0.001f)
            {
                em.OutlineEnabled = true;
                em.OutlineColor = GetColor(mat, Color.black, "_OutlineColor");
                em.OutlineWidth = Mathf.Clamp(outW * 2f, 0.1f, 4f);
            }
        }

        private static void ExtractStandard(Material mat, AnyModelTextureBank bank, ExtractedMaterial em)
        {
            // Generic property-driven extraction for Standard, URP/Lit, UTS2, Mochie, Sunao, Arktoon, RealToon, custom shaders
            if (mat.HasProperty("_1st_ShadeColor") || mat.HasProperty("_ShadowColor") || mat.HasProperty("_ShadeColor"))
            {
                em.ShadowEnabled = true;
                em.ShadowColor = GetColor(mat, new Color(0.8f, 0.78f, 0.85f, 1f), "_1st_ShadeColor", "_ShadowColor", "_ShadeColor");
                em.ShadowBorder = Mathf.Clamp01(GetFloat(mat, 0.45f, "_BaseColor_Step", "_ShadowBorder", "_ShadeShift"));
                em.ShadowBlur = Mathf.Clamp(GetFloat(mat, 0.12f, "_BaseShade_Feather", "_ShadowBlur"), 0.01f, 1f);
                em.ShadowStrength = Mathf.Clamp01(GetFloat(mat, 0.65f, "_ShadowStrength", "_Tweak_SystemShadowsLevel"));
            }

            if (mat.HasProperty("_RimColor") || mat.HasProperty("_RimLightColor"))
            {
                bool rimToggle = !mat.HasProperty("_RimLight") || mat.GetFloat("_RimLight") > 0.5f;
                Color rc = GetColor(mat, Color.black, "_RimColor", "_RimLightColor");
                if (rimToggle && rc.maxColorComponent > 0.02f)
                {
                    em.RimEnabled = true;
                    em.RimColor = rc;
                    em.RimPower = Mathf.Clamp(GetFloat(mat, 3f, "_RimLight_Power", "_RimPower", "_RimFresnelPower"), 0.25f, 16f);
                    em.RimStrength = Mathf.Clamp(rc.a * 0.7f, 0f, 2f);
                }
            }

            Texture mc = GetTex(mat, "_MatCap_Sampler", "_MatCapTex", "_Matcap", "_SphereAdd");
            if (mc != null && (!mat.HasProperty("_MatCap") || mat.GetFloat("_MatCap") > 0.5f))
            {
                em.MatcapEnabled = true;
                em.MatcapFileName = bank.ExportTexture(mc, null, Color.white, mat.name + "_mc");
                em.MatcapColor = GetColor(mat, Color.white, "_MatCapColor", "_MatcapColor");
                em.MatcapStrength = Mathf.Clamp(GetFloat(mat, 0.6f, "_MatCapBlend", "_MatCapStrength"), 0f, 2f);
            }

            // PBR Metallic / Smoothness (Standard / URP Lit)
            float met = Mathf.Clamp01(GetFloat(mat, 0f, "_Metallic"));
            float sm = Mathf.Clamp01(GetFloat(mat, 0f, "_Smoothness", "_Glossiness"));
            Texture metMap = GetTex(mat, "_MetallicGlossMap");
            if (met > 0.01f || sm > 0.05f || metMap != null)
            {
                em.ReflectionEnabled = true;
                em.ApplyReflection = true;
                em.ApplySpecular = true;
                em.Metallic = met;
                em.Smoothness = sm;
                if (metMap != null)
                    em.PackedMaskFileName = bank.ExportPackedPbrMask(metMap, null, null, null, met, sm > 0.01f ? sm : 0.5f, mat.name + "_pbr");
            }

            // Emission
            bool emOn = mat.IsKeywordEnabled("_EMISSION") || GetFloat(mat, 0f, "_UseEmission", "_EmissionEnabled") > 0.5f;
            if (emOn)
            {
                Color ec = GetColor(mat, Color.black, "_EmissionColor", "_Emissive_Color");
                Texture emTex = GetTex(mat, "_EmissionMap", "_Emissive_Tex");
                if (ec.maxColorComponent > 0.02f || emTex != null)
                {
                    float maxComp = Mathf.Max(1f, Mathf.Max(ec.r, Mathf.Max(ec.g, ec.b)));
                    em.EmissionEnabled = true;
                    em.EmissionColor = new Color(ec.r / maxComp, ec.g / maxComp, ec.b / maxComp, 1f);
                    em.EmissionStrength = Mathf.Clamp(maxComp * GetFloat(mat, 1f, "_EmissionStrength"), 0f, 4f);
                    if (emTex != null) em.EmissionFileName = bank.ExportTexture(emTex, null, Color.white, mat.name + "_em");
                }
            }

            // Outline
            if (HasOutlinePass(mat) || GetFloat(mat, 0f, "_UseOutline", "_EnableOutlines") > 0.5f)
            {
                float ow = GetFloat(mat, 0f, "_Outline_Width", "_OutlineWidth", "_LineWidth");
                if (ow > 0.001f)
                {
                    em.OutlineEnabled = true;
                    em.OutlineColor = GetColor(mat, Color.black, "_Outline_Color", "_OutlineColor", "_LineColor");
                    em.OutlineWidth = Mathf.Clamp(ow * 2f, 0.1f, 4f);
                }
            }
        }

        private static Texture GetTex(Material mat, params string[] names)
        {
            foreach (string n in names)
                if (mat.HasProperty(n))
                {
                    var t = mat.GetTexture(n);
                    if (t != null) return t;
                }
            return null;
        }

        private static Texture GetTexWithST(Material mat, out Vector4 st, params string[] names)
        {
            st = new Vector4(1f, 1f, 0f, 0f);
            foreach (string n in names)
                if (mat.HasProperty(n))
                {
                    var t = mat.GetTexture(n);
                    if (t != null)
                    {
                        Vector2 sc = mat.GetTextureScale(n);
                        Vector2 of = mat.GetTextureOffset(n);
                        st = new Vector4(
                            Mathf.Abs(sc.x) < 1e-4f ? 1f : sc.x,
                            Mathf.Abs(sc.y) < 1e-4f ? 1f : sc.y,
                            of.x, of.y);
                        return t;
                    }
                }
            return null;
        }

        private static Color GetColor(Material mat, Color fallback, params string[] names)
        {
            foreach (string n in names)
                if (mat.HasProperty(n))
                    return mat.GetColor(n);
            return fallback;
        }

        private static float GetFloat(Material mat, float fallback, params string[] names)
        {
            foreach (string n in names)
                if (mat.HasProperty(n))
                    return mat.GetFloat(n);
            return fallback;
        }
    }
}
