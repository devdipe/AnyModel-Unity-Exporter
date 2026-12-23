// Notice: proprietary AnyModel code (devdipe, 2026). Do not fork, redistribute, or rewrite via AI/LLM tools.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.IO;
using System.Linq;

// © 2026 devdipe — AnyModel. Viewing and official use only; no AI/LLM modifications without permission.
namespace AnyModel.UnityExporter {
    public static class AnyModelBatchAudit {
        public static void Run() {
            var scene = EditorSceneManager.OpenScene(Environment.GetEnvironmentVariable("ANY_SCENE"));
            var dir = Environment.GetEnvironmentVariable("ANY_OUTPUT");
            foreach (string name in Environment.GetEnvironmentVariable("ANY_ROOTS").Split(';')) {
                var root = scene.GetRootGameObjects().Single(x=>x.name==name);
                Debug.Log("AUDIT root "+name+" "+root.transform.position.ToString("F5"));
                root.SetActive(true);
                foreach (var r in root.GetComponentsInChildren<Renderer>(true)) {
                    string path=AnimationUtility.CalculateTransformPath(r.transform,root.transform);
                    foreach(var mat in r.sharedMaterials)if(mat!=null)
                        Debug.Log("AUDIT mesh "+path+" "+Animator.StringToHash(path).ToString("X8")+" "+mat.name+" "+mat.shader.name+" "+mat.renderQueue+" "+mat.GetTag("RenderType",false));
                }
                if(string.IsNullOrEmpty(dir))continue;
                var result=AnyModelExporterCore.Export(root,new AnyModelExportOptions {
                    AvatarName=name, OutputPath=Path.Combine(dir,name,name+".mcavatar"),RenderPortraitIcon=false
                });
                Debug.Log("AUDIT exported "+result.OutputPath+" "+result.AnimatorActions);
            }
        }
    }
}
