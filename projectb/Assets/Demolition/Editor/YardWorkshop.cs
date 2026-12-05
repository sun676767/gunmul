using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BombWorld;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace BombWorld.Editor
{
    public sealed class YardWorkshop : EditorWindow
    {
        internal const string Root = "Assets/Demolition";
        internal const string Data = Root + "/Data/";
        internal const string Yard = Root + "/Scenes/DemolitionYard.unity";
        internal const string Depot = Root + "/Scenes/ToolDepot.unity";
        const string Package = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        string message;
        bool importing;

        [MenuItem("Tools/Bomb World/Yard Workshop %#y")]
        public static void Open() => GetWindow<YardWorkshop>("Yard Workshop");

        void OnGUI()
        {
            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("BOMB WORLD   /   YARD WORKSHOP", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("모듈 프리팹, 밸런스 데이터, 게임 및 상점 씬을 생성합니다. 기존 에셋은 유지합니다.", MessageType.Info);
            using (new EditorGUI.DisabledScope(importing || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("철거 현장 에셋 생성", GUILayout.Height(34))) Generate();
                using (new EditorGUI.DisabledScope(!File.Exists(Yard)))
                {
                    if (GUILayout.Button("게임 씬 열기") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        EditorSceneManager.OpenScene(Yard);
                    if (GUILayout.Button("상점 씬 열기") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        EditorSceneManager.OpenScene(Depot);
                    if (GUILayout.Button("튜토리얼 에셋 준비")) YardLessonAssets.Install();
                    if (File.Exists(YardLessonAssets.Tutorial) && GUILayout.Button("TutoScene 열기") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        EditorSceneManager.OpenScene(YardLessonAssets.Tutorial);
                }
            }
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.None);
        }

        void Generate()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                CreateAssets();
                return;
            }
            importing = true;
            message = "TextMeshPro 기본 리소스 가져오는 중…";
            AssetDatabase.importPackageCompleted += Imported;
            AssetDatabase.importPackageFailed += ImportFailed;
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(Package);
            AssetDatabase.ImportPackage(Path.Combine(package.resolvedPath, "Package Resources/TMP Essential Resources.unitypackage"), false);
        }

        void Imported(string package)
        {
            if (!package.Contains("TMP Essential")) return;
            importing = false;
            Unsubscribe();
            EditorApplication.delayCall += CreateAssets;
        }

        void ImportFailed(string package, string error)
        {
            importing = false;
            Unsubscribe();
            message = error;
            Repaint();
        }

        void Unsubscribe()
        {
            AssetDatabase.importPackageCompleted -= Imported;
            AssetDatabase.importPackageFailed -= ImportFailed;
        }

        internal static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        void CreateAssets()
        {
            foreach (var folder in new[] { "Data", "Prefabs", "Materials", "Scenes" }) Folder(Root + "/" + folder);
            var catalog = AssetDatabase.LoadAssetAtPath<YardCatalog>(Data + "Yard.asset");
            if (!catalog)
            {
                catalog = CreateInstance<YardCatalog>();
                catalog.tools = new[]
                {
                    Tool("driver", "임팩트 드라이버", "한 부위를 빠르게 타격", 0, 24, 0, .29f, "#F5C560"),
                    Tool("pulse", "펄스 브레이커", "충격파로 인접 부위 파괴", 65, 63, 2.4f, .55f, "#79DBD0"),
                    Tool("seismic", "지진 해머", "넓은 범위에 강한 충격", 185, 132, 4.6f, .92f, "#FE9068")
                };
                catalog.contracts = new[] { "정비 작업동", "항만 창고", "조립 공장", "관제 센터", "냉각 타워", "연구 본관", "중앙 통제탑", "스카이 터미널" };
                catalog.column = YardGeometry.Module(PieceType.Column);
                catalog.facade = YardGeometry.Module(PieceType.Facade);
                catalog.slab = YardGeometry.Module(PieceType.Slab);
                catalog.rubble = YardGeometry.Material("Concrete", "#D6CEAF");
                catalog.signal = YardGeometry.Material("Signal", "#FFD077", true);
                catalog.lettering = FontAtlas();
                AssetDatabase.CreateAsset(catalog, Data + "Yard.asset");
            }
            CreateScene(Yard, () => YardLayout.Game(catalog));
            CreateScene(Depot, () => YardLayout.Shop(catalog));
            YardLessonAssets.Install();
            RegisterScenes();
            AssetDatabase.SaveAssets();
            message = "생성 완료. 게임 씬을 열고 Play를 누르세요.";
            Debug.Log("Bomb World: both scenes and the yard catalog are ready.");
            Repaint();
        }

        internal static void RegisterScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new(Yard, true), new(Depot, true)
            };
            scenes.AddRange(EditorBuildSettings.scenes.Where(s => s.path != Yard && s.path != Depot));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void CreateScene(string path, Action create)
        {
            if (File.Exists(path)) return;
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                create();
                if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static ToolSpec Tool(string id, string title, string description, int price, float damage, float radius, float interval, string hex)
        {
            var path = Data + id + ".asset";
            var spec = AssetDatabase.LoadAssetAtPath<ToolSpec>(path);
            if (spec) return spec;
            spec = CreateInstance<ToolSpec>();
            spec.id = id;
            spec.title = title;
            spec.description = description;
            spec.price = price;
            spec.damage = damage;
            spec.radius = radius;
            spec.interval = interval;
            ColorUtility.TryParseHtmlString(hex, out spec.accent);
            AssetDatabase.CreateAsset(spec, path);
            return spec;
        }

        static TMP_FontAsset FontAtlas()
        {
            string path = Data + "Yard Lettering.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing) return existing;
            string source = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "NotoSansKR-VF.ttf");
            var font = File.Exists(source)
                ? TMP_FontAsset.CreateFontAsset(source, 0, 48, 6, GlyphRenderMode.SDFAA, 2048, 2048)
                : TMP_FontAsset.CreateFontAsset("Noto Sans KR", "Regular", 48);
            if (!font) throw new InvalidOperationException("Noto Sans KR is required to bake the Korean UI atlas.");
            var chars = new SortedSet<char>(Enumerable.Range(32, 95).Select(c => (char)c));
            foreach (string file in Directory.GetFiles(Root, "*.cs", SearchOption.AllDirectories))
                foreach (char c in File.ReadAllText(file)) if (c >= 0xac00 && c <= 0xd7a3) chars.Add(c);
            chars.Add('•');
            chars.Add('·');
            if (!font.TryAddCharacters(new string(chars.ToArray()), out string missing))
                throw new InvalidOperationException("Missing UI glyphs: " + missing);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.name = "Yard Lettering";
            AssetDatabase.CreateAsset(font, path);
            font.material.name = "Yard Lettering SDF";
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var atlas in font.atlasTextures)
                if (atlas) { atlas.name = "Yard Glyphs"; AssetDatabase.AddObjectToAsset(atlas, font); }
            EditorUtility.SetDirty(font);
            return font;
        }
    }

    // Importing a pre-generated kit also installs its two scenes in the player scene list.
    sealed class YardSceneImport : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] previous)
        {
            if (!imported.Contains(YardWorkshop.Yard) && !imported.Contains(YardWorkshop.Depot)) return;
            if (!File.Exists(YardWorkshop.Yard) || !File.Exists(YardWorkshop.Depot)) return;
            if (!EditorBuildSettings.scenes.Any(s => s.path == YardWorkshop.Yard || s.path == YardWorkshop.Depot))
                EditorApplication.delayCall += YardWorkshop.RegisterScenes;
        }
    }
}
