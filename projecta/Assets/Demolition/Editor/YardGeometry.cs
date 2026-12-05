using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BombWorld.Editor
{
    internal static class YardGeometry
    {
        internal static Material Material(string name, string color, bool unlit = false)
        {
            string path = YardWorkshop.Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            material.name = name;
            ColorUtility.TryParseHtmlString(color, out var tint);
            material.SetColor("_BaseColor", tint);
            if (!unlit) material.SetFloat("_Smoothness", .22f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static GameObject Block(Transform root, string name, Vector3 pos, Vector3 size, Material mat, bool collider = false,
            PrimitiveType shape = PrimitiveType.Cube)
        {
            var block = GameObject.CreatePrimitive(shape);
            block.name = name;
            block.transform.SetParent(root, false);
            block.transform.localPosition = pos;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(block.GetComponent<Collider>());
            return block;
        }

        internal static BuildingPiece Module(PieceType type)
        {
            string path = YardWorkshop.Root + "/Prefabs/" + type + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing.GetComponent<BuildingPiece>();
            var concrete = Material("Concrete", "#D6CEAF");
            var steel = Material("Midnight Steel", "#283E43");
            var ochre = Material("Traffic Orange", "#F29349");
            var glass = Material("Petrol Glass", "#447F87");
            var light = Material("Pale Trim", "#F3E3BC");
            var root = new GameObject(type.ToString());
            try
            {
                var part = root.AddComponent<BuildingPiece>();
                part.type = type;
                Vector3 size;
                GameObject main;
                if (type == PieceType.Column)
                {
                    size = new Vector3(.66f, 2.16f, .66f);
                    main = Block(root.transform, "Concrete pier", Vector3.zero, size, ochre);
                    foreach (float y in new[] { -.87f, .89f })
                        Block(root.transform, "Steel collar", Vector3.up * y, new Vector3(.70f, .15f, .70f), steel);
                    part.strength = 1.25f;
                }
                else if (type == PieceType.Facade)
                {
                    size = new Vector3(4.23f, 1.94f, .25f);
                    main = Block(root.transform, "Window band", Vector3.zero, size, glass);
                    Block(root.transform, "Spandrel", new Vector3(0, -.66f, -.06f), new Vector3(4.24f,.63f,.27f), concrete);
                    Block(root.transform, "Lintel", new Vector3(0, .86f, -.08f), new Vector3(4.24f,.22f,.29f), light);
                    foreach (float x in new[] { -1.35f, 0, 1.35f })
                        Block(root.transform, "Mullion", new Vector3(x,.23f,-.13f), new Vector3(.09f,1.13f,.11f), steel);
                    Block(root.transform, "Sill", new Vector3(0,-.33f,-.14f), new Vector3(4.24f,.10f,.15f), light);
                    part.strength = .72f;
                }
                else
                {
                    size = new Vector3(5.72f, .24f, 5.72f);
                    main = Block(root.transform, "Floor plate", Vector3.zero, size, concrete);
                    Block(root.transform, "Recessed deck", Vector3.up * .126f, new Vector3(5.34f,.025f,5.34f), steel);
                    for (int i = 0; i < 3; i++)
                        Block(root.transform, "Deck seam", new Vector3(i * 1.35f - 1.35f,.143f,0), new Vector3(.035f,.012f,5.34f), glass);
                    part.strength = 2.35f;
                }
                part.surface = main.GetComponent<Renderer>();
                root.AddComponent<BoxCollider>().size = size;
                return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<BuildingPiece>();
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static Camera Environment(bool yard)
        {
            var cam = new GameObject("Site Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            var camera = cam.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.16f,.27f,.29f);
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            var rot = Quaternion.Euler(18,32,0);
            cam.transform.SetPositionAndRotation(Vector3.up * 2.12f - rot * Vector3.forward * 30, rot);
            if (!yard) return camera;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.72f,.77f,.79f);
            var sun = new GameObject("Afternoon sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.7f;
            sun.color = new Color(1,.92f,.78f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48,-36,0);
            var yardRoot = new GameObject("Demolition site").transform;
            var ground = Material("Site Ground", "#496666");
            var pad = Material("Bunker", "#6D827B");
            var paint = Material("Line Paint", "#DDC095");
            var coal = Material("Midnight Steel", "#283E43");
            var orange = Material("Traffic Orange", "#F29349");
            Block(yardRoot, "Yard floor", new Vector3(0,-.50f,0), new Vector3(180,.48f,180), ground, true);
            Block(yardRoot, "Foundation", new Vector3(0,-.15f,0), new Vector3(10,.28f,9), pad, true);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(yardRoot,"Pad marking",new Vector3(side * 4.62f,0,0),new Vector3(.045f,.015f,8.1f),paint);
                Block(yardRoot,"Pad marking",new Vector3(0,0,side * 4.03f),new Vector3(9.28f,.015f,.045f),paint);
                for (int i = -4; i <= 4; i++)
                    Block(yardRoot,"Lane dash",new Vector3(i * 3.1f,-.25f,side * 7.2f),new Vector3(1.4f,.018f,.08f),paint);
                for (int i = -1; i <= 1; i++)
                {
                    var at = new Vector3(side * 5.45f, -.13f, i * 2.75f);
                    Block(yardRoot,"Bollard foot",at,new Vector3(.43f,.22f,.43f),coal);
                    Block(yardRoot,"Bollard",at + Vector3.up * .48f,new Vector3(.23f,.41f,.23f),orange,false,PrimitiveType.Cylinder);
                    Block(yardRoot,"Reflector",at + Vector3.up * .71f,new Vector3(.24f,.068f,.24f),paint,false,PrimitiveType.Cylinder);
                }
            }
            for (int i = 0; i < 10; i++)
            {
                var mark = Block(yardRoot, "Apron hatch", new Vector3(-3.9f + i * .85f,-.25f,-5.4f),
                    new Vector3(.16f,.018f,1.05f),paint);
                mark.transform.rotation = Quaternion.Euler(0,-32,0);
            }
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(8 + i * 3, .43f, 6 + i % 2 * 3);
                var container = Block(yardRoot,"Freight container",at,new Vector3(2.4f,1.4f,4.7f), i == 1 ? orange : coal);
                for (int r = 0; r < 8; r++)
                    Block(yardRoot,"Container rib",container.transform.position + new Vector3(-1.21f,0,-2 + r * .57f),new Vector3(.08f,1.38f,.075f),pad);
            }
            return camera;
        }
    }
}
