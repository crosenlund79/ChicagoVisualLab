using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Chicago.Lab.EditorTools
{
    /// <summary>Makes the project what the lab needs: 2D, gamma colour as ChicagoUnity, URP's 2D renderer, and a scene for each exhibit.</summary>
    public static class LabSetup
    {
        const string Settings = "Assets/ChicagoLab/Settings", Scenes = "Assets/ChicagoLab/Scenes";

        [MenuItem("Chicago Lab/2 Set up project and scenes")]
        public static void Run()
        {
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.companyName = "Frogbox";
            PlayerSettings.productName = "ChicagoVisualLab";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.enableFrameTimingStats = true;
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;

            Directory.CreateDirectory(Settings);
            Directory.CreateDirectory(Scenes);
            AssetDatabase.Refresh();
            string rendererPath = Settings + "/LabRenderer2D.asset", pipelinePath = Settings + "/LabPipeline.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 4;       // the buildings' edges; sprites don't need it
            pipeline.renderScale = 1;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int was = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(was, false);

            // shaders that are only ever found by name must still be in the player
            var always = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var list = always.FindProperty("m_AlwaysIncludedShaders");
            foreach (string name in new[] { "ChicagoLab/World", "ChicagoLab/Sprite", "ChicagoLab/Mist", "ChicagoLab/Rain", "Hidden/ChicagoLab/Light" })
            {
                var shader = Shader.Find(name);
                if (shader == null) { Debug.LogError("[Lab] shader missing: " + name); continue; }
                if (Enumerable.Range(0, list.arraySize).Any(i => list.GetArrayElementAtIndex(i).objectReferenceValue == shader)) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            always.ApplyModifiedPropertiesWithoutUndo();

            var build = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            foreach (Exhibit e in new[] { Exhibit.Street, Exhibit.Speakeasy, Exhibit.Cemetery, Exhibit.LineUp })
            {
                string path = $"{Scenes}/{e}.unity";
                if (!File.Exists(path))
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    new GameObject("Lab").AddComponent<LabDirector>().exhibit = e;
                    EditorSceneManager.SaveScene(scene, path);
                }
                build.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = build.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Lab] project set up: " + string.Join(", ", build.Select(s => s.path)));
        }
    }
}
