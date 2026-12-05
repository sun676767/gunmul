using UnityEngine;
using UnityEngine.InputSystem;

namespace BombWorld
{
    // A self-contained lab: edit these values in the Inspector before or during Play.
    public sealed class DebriTutorial : MonoBehaviour
    {
        [Header("Raycast")]
        [Min(1)] public float range = 100f;
        [Header("Debris (changes apply to the next hit)")]
        [Tooltip("Optional prefab with a Renderer and Collider. Empty uses cubes.")]
        public GameObject debrisPrefab;
        public Material debrisMaterial;
        [Range(1, 100)] public int debrisCount = 24;
        [Min(.01f)] public float debrisSize = .25f;
        [Min(.01f)] public float debrisMass = .3f;
        [Min(0)] public float launchSpeed = 5f;
        [Min(0)] public float spin = 3f;
        [Min(.1f)] public float lifetime = 5f;

        Camera view;
        GameObject wall;
        Transform fragments;
        string status = "Click the wall to break it. R: reset";

        void Start()
        {
            var cameraObject = new GameObject("Lab Camera");
            view = cameraObject.AddComponent<Camera>();
            cameraObject.transform.position = new Vector3(0, 2.2f, -8);
            cameraObject.transform.LookAt(new Vector3(0, 1.7f, 0));
            cameraObject.AddComponent<AudioListener>();
            var lightObject = new GameObject("Lab Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(50, -30, 0);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0, -.25f, 0);
            floor.transform.localScale = new Vector3(16, .5f, 16);
            fragments = new GameObject("Debris").transform;
            ResetWall();
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) ResetWall();
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame || view == null) return;
            Ray ray = view.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit, range, Physics.DefaultRaycastLayers) && hit.collider.gameObject == wall)
            {
                BreakWall(hit);
                status = "Hit at " + hit.point.ToString("F2") + " | R: reset";
            }
            else status = "No wall hit | R: reset";
        }

        void ResetWall()
        {
            if (wall != null) Destroy(wall);
            if (fragments != null)
                for (int i = fragments.childCount - 1; i >= 0; i--) Destroy(fragments.GetChild(i).gameObject);
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Breakable Wall";
            wall.transform.position = new Vector3(0, 1.5f, 0);
            wall.transform.localScale = new Vector3(4, 3, .4f);
            status = "Click the wall to break it. R: reset";
        }

        void BreakWall(RaycastHit hit)
        {
            Bounds bounds = hit.collider.bounds;
            // Disable immediately so a second ray cannot hit the pending-destruction wall.
            hit.collider.enabled = false;
            wall.SetActive(false);
            Destroy(wall);
            wall = null;
            int count = Mathf.Clamp(debrisCount, 1, 100);
            for (int i = 0; i < count; i++)
            {
                Vector3 position = new Vector3(Random.Range(bounds.min.x, bounds.max.x),
                    Random.Range(bounds.min.y, bounds.max.y), Random.Range(bounds.min.z, bounds.max.z));
                GameObject chunk = debrisPrefab != null ? Instantiate(debrisPrefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
                chunk.name = "Debris " + (i + 1);
                chunk.transform.SetParent(fragments, false);
                chunk.transform.position = position;
                chunk.transform.rotation = Random.rotation;
                chunk.transform.localScale = Vector3.one * Mathf.Max(.01f, debrisSize) * Random.Range(.7f, 1.3f);
                chunk.layer = LayerMask.NameToLayer("Ignore Raycast");
                if (debrisMaterial != null)
                    foreach (var renderer in chunk.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = debrisMaterial;
                var body = chunk.GetComponent<Rigidbody>();
                if (body == null) body = chunk.AddComponent<Rigidbody>();
                body.isKinematic = false;
                body.mass = Mathf.Max(.01f, debrisMass);
                Vector3 direction = (position - hit.point).normalized + hit.normal * .8f + Vector3.up * .35f;
                body.linearVelocity = direction.normalized * Mathf.Max(0, launchSpeed);
                body.angularVelocity = Random.insideUnitSphere * Mathf.Max(0, spin);
                Destroy(chunk, Mathf.Max(.1f, lifetime));
            }
        }

        void OnGUI()
        {
            GUI.Box(new Rect(12, 12, 380, 58), "DEBRIS LAB   |   Left click: break   |   R: reset\n" + status);
        }
    }
}

