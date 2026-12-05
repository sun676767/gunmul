using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace BombWorld.Editor
{
    public static class YardLessonAssets
    {
        public const string Tutorial = YardWorkshop.Root + "/Scenes/TutoScene.unity";
        const string Rig = YardWorkshop.Root + "/Prefabs/YardControls.prefab";

        public static void Install()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<YardCatalog>(YardWorkshop.Data + "Yard.asset");
            if (!catalog) throw new FileNotFoundException("Generate the yard catalog first.");
            if (catalog.stages == null || catalog.stages.Length == 0) DesignStages(catalog);
            var demo = SceneManager.GetSceneByPath(YardWorkshop.Yard);
            bool opened = !demo.isLoaded;
            if (opened) demo = EditorSceneManager.OpenScene(YardWorkshop.Yard, OpenSceneMode.Additive);
            try
            {
                var game = InScene<DemolitionYard>(demo);
                bool changed = false;
                if (!game.annex)
                {
                    var annex = new GameObject("Impact annex");
                    SceneManager.MoveGameObjectToScene(annex,demo);
                    game.annex = annex.transform;
                    game.annex.position = new Vector3(.4f,0,3.85f);
                    AddAnnexPart(catalog.column,game.annex,-1.47f);
                    AddAnnexPart(catalog.column,game.annex,1.47f);
                    AddAnnexPart(catalog.facade,game.annex,0);
                    changed = true;
                }
                if (!game.tower.GetComponent<ModularBuilding>()) { game.tower.gameObject.AddComponent<ModularBuilding>(); changed = true; }
                if (!game.comboLabel)
                {
                    var label = Object.Instantiate(game.titleLabel, game.titleLabel.canvas.transform);
                    label.name = "Debris combo";
                    var r = label.rectTransform;
                    r.anchorMin = r.anchorMax = new Vector2(.5f,.72f);
                    r.pivot = new Vector2(.5f,.5f);
                    r.anchoredPosition = Vector2.zero;
                    r.sizeDelta = new Vector2(310,54);
                    label.alignment = TextAlignmentOptions.Center;
                    label.fontSize = 35;
                    label.color = new Color(1,.81f,.42f);
                    label.text = "CHAIN  x1";
                    label.gameObject.SetActive(false);
                    game.comboLabel = label;
                    changed = true;
                }
                if (changed && !EditorSceneManager.SaveScene(demo)) throw new IOException(YardWorkshop.Yard);
                if (!File.Exists(Tutorial))
                {
                    if (!AssetDatabase.CopyAsset(YardWorkshop.Yard,Tutorial)) throw new IOException(Tutorial);
                    var starter = EditorSceneManager.OpenScene(Tutorial,OpenSceneMode.Additive);
                    try
                    {
                        var controls = InScene<DemolitionYard>(starter);
                        var tower = controls.tower;
                        controls.siteLabel.canvas.transform.SetParent(controls.transform, true);
                        InScene<EventSystem>(starter).transform.SetParent(controls.transform, true);
                        controls.tower = null;
                        controls.annex = null;
                        controls.view = null;
                        if (!File.Exists(Rig) && !PrefabUtility.SaveAsPrefabAsset(controls.gameObject,Rig)) throw new IOException(Rig);
                        Object.DestroyImmediate(controls.gameObject);
                        Object.DestroyImmediate(tower.GetComponent<ModularBuilding>());
                        tower.name = "ModularBuilding";
                        if (!EditorSceneManager.SaveScene(starter)) throw new IOException(Tutorial);
                    }
                    finally { EditorSceneManager.CloseScene(starter,true); }
                }
                AssetDatabase.SaveAssets();
            }
            finally { if (opened) EditorSceneManager.CloseScene(demo,true); }
        }

        static void AddAnnexPart(BuildingPiece prefab, Transform parent, float x)
        {
            var part = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject,parent);
            part.transform.localPosition = new Vector3(x,.65f,0);
            part.transform.localScale = Vector3.one * .6f;
        }

        static T InScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<T>(true) is T found) return found;
            throw new System.InvalidOperationException($"{scene.name} is missing {typeof(T).Name}.");
        }

        static void DesignStages(YardCatalog catalog)
        {
            var concrete = catalog.rubble;
            var brick = YardGeometry.Material("Brick Cladding", "#BA7254");
            var reinforced = YardGeometry.Material("Reinforced Concrete", "#8EA7A0");
            var alloy = YardGeometry.Material("Alloy Plate", "#617D94");
            catalog.stages = new[] {
                Stage(2,FloorPlan.Straight,1,1,"CAST",concrete,1),
                Stage(3,FloorPlan.Straight,1.27f,.85f,"CAST",concrete,1),
                Stage(4,FloorPlan.Setback,1.28f,1,"BRICK",brick,1.18f),
                Stage(5,FloorPlan.Offset,.96f,1.17f,"BRICK",brick,1.18f),
                Stage(6,FloorPlan.Taper,1.24f,1.16f,"RC",reinforced,1.42f),
                Stage(7,FloorPlan.Setback,1.06f,1.34f,"RC",reinforced,1.42f),
                Stage(8,FloorPlan.Offset,1.25f,.94f,"ALLOY",alloy,1.72f),
                Stage(9,FloorPlan.Taper,1.42f,1.08f,"ALLOY",alloy,1.72f)
            };
            EditorUtility.SetDirty(catalog);
        }

        static StageDesign Stage(int floors, FloorPlan plan, float x, float z, string grade, Material material, float toughness)
            => new StageDesign { floors=floors, plan=plan, footprint=new Vector2(x,z), grade=grade, cladding=material, toughness=toughness };
    }
}
