using UnityEngine;

namespace BombWorld
{
    public sealed class BreakEffects : MonoBehaviour
    {
        const int Capacity = 96;
        readonly Rigidbody[] chunks = new Rigidbody[Capacity];
        readonly Renderer[] skins = new Renderer[Capacity];
        readonly DebrisImpact[] impacts = new DebrisImpact[Capacity];
        PhysicsMaterial contactMaterial;
        DemolitionYard yard;
        readonly float[] expires = new float[Capacity];
        int cursor;
        LineRenderer ring, streak;
        float pulseStart, ringSize;
        Vector3 center;
        Quaternion ringRotation;
        Color pulseColor;
        AudioSource audioSource;
        AudioClip impact, crumble;
        MaterialPropertyBlock tint;
        bool preserveDebrisMaterialColor;
        public float Shake { get; private set; }

        public void Prepare(YardCatalog catalog)
        {
            yard = GetComponent<DemolitionYard>();
            contactMaterial = new PhysicsMaterial("Rubble contact") {
                bounciness = catalog.restitution, bounceCombine = PhysicsMaterialCombine.Maximum,
                dynamicFriction = .48f, staticFriction = .55f
            };
            tint = new MaterialPropertyBlock();
            preserveDebrisMaterialColor = catalog.preserveDebrisMaterialColor;
            for (int i = 0; i < Capacity; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = "Rubble";
                if (catalog.debrisMesh) g.GetComponent<MeshFilter>().sharedMesh = catalog.debrisMesh;
                g.transform.SetParent(transform);
                g.layer = LayerMask.NameToLayer("Ignore Raycast");
                skins[i] = g.GetComponent<Renderer>();
                skins[i].sharedMaterial = catalog.rubble;
                chunks[i] = g.AddComponent<Rigidbody>();
                chunks[i].collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                g.GetComponent<Collider>().sharedMaterial = contactMaterial;
                impacts[i] = g.AddComponent<DebrisImpact>();
                g.SetActive(false);
            }
            ring = Line("Pressure ring", catalog.signal, 41);
            streak = Line("Impact trail", catalog.signal, 2);
            pulseStart = -10;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            impact = Sound("Pulse", .16f, 260, 54, .32f);
            crumble = Sound("Collapse", .53f, 108, 30, .82f);
        }

        LineRenderer Line(string label, Material material, int count)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = count;
            line.enabled = false;
            return line;
        }

        static AudioClip Sound(string label, float seconds, float from, float to, float noise)
        {
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(rate * seconds)];
            var random = new System.Random(77);
            float phase = 0, filtered = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / samples.Length;
                phase += Mathf.Lerp(from, to, t) * Mathf.PI * 2 / rate;
                filtered = Mathf.Lerp(filtered, (float)random.NextDouble() * 2 - 1, .38f);
                samples[i] = Mathf.Min(1, i / 50f) * Mathf.Pow(1 - t, 2.7f)
                    * Mathf.Lerp(Mathf.Sin(phase), filtered, noise);
            }
            var clip = AudioClip.Create(label, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Strike(Vector3 point, Vector3 normal, Vector3 start, ToolSpec tool)
        {
            center = point + normal * .08f;
            ringRotation = Quaternion.FromToRotation(Vector3.forward, normal);
            ringSize = .65f + tool.radius * .5f;
            pulseStart = Time.time;
            pulseColor = tool.accent;
            streak.SetPosition(0, start);
            streak.SetPosition(1, center);
            Shake = Mathf.Max(Shake, .08f + tool.radius * .022f);
            Scatter(center, Vector3.one * .25f, tool.accent, 5, .12f);
            audioSource.pitch = Random.Range(.94f, 1.06f);
            audioSource.PlayOneShot(impact, .52f);
        }

        public void CollapseSound()
        {
            Shake = Mathf.Max(Shake, .36f);
            audioSource.PlayOneShot(crumble, .85f);
        }

        public void Scatter(Vector3 position, Vector3 size, Color color, int count, float scale,
            Vector3 direction = default, float launchSpeed = 4, int shot = 0, int generation = 0,
            Quaternion? orientation = null)
        {
            for (int i = 0; i < count; i++)
            {
                int j = cursor++ % Capacity;
                var body = chunks[j];
                body.gameObject.SetActive(true);
                var random = Random.insideUnitSphere;
                bool forwardChip = generation > 0 && i < 2;
                // Two fragments carry the incoming momentum through the break. The remainder fan outward.
                Vector3 offset = forwardChip ? new Vector3(i == 0 ? -.12f : .12f, -.08f, 0) : random * .4f;
                body.position = position + (orientation ?? Quaternion.identity) * Vector3.Scale(offset, size);
                body.rotation = Random.rotation;
                float edge = Random.Range(.65f, 1.3f) * scale;
                body.transform.localScale = Vector3.one * edge;
                body.mass = Mathf.Clamp(edge * edge * edge * 44, .08f, 4);
                if (!preserveDebrisMaterialColor)
                {
                    tint.SetColor("_BaseColor", color);
                    skins[j].SetPropertyBlock(tint);
                }
                else skins[j].SetPropertyBlock(null);
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                impacts[j].Arm(yard, shot, generation);
                Vector3 axis = forwardChip ? (direction.normalized + random * .075f).normalized
                    : (direction.normalized * .8f + random + Vector3.up * .28f).normalized;
                body.AddForce(axis * launchSpeed * body.mass, ForceMode.Impulse);
                body.AddTorque(Random.insideUnitSphere * (.09f * body.mass), ForceMode.Impulse);
                expires[j] = Time.time + Random.Range(.8f, 1.7f);
            }
        }

        void Update()
        {
            if (ring == null) return;
            Shake = Mathf.MoveTowards(Shake, 0, Time.deltaTime * .85f);
            for (int i = 0; i < Capacity; i++)
                if (chunks[i].gameObject.activeSelf && Time.time > expires[i])
                    chunks[i].gameObject.SetActive(false);
            float t = (Time.time - pulseStart) / .26f;
            ring.enabled = t < 1;
            streak.enabled = t < .28f;
            if (!ring.enabled) return;
            tint.SetColor("_BaseColor", pulseColor);
            ring.SetPropertyBlock(tint);
            streak.SetPropertyBlock(tint);
            ring.widthMultiplier = Mathf.Lerp(.085f, .006f, t);
            streak.widthMultiplier = Mathf.Lerp(.07f, .01f, t);
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2 / (ring.positionCount - 1);
                var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                ring.SetPosition(i, center + ringRotation * radial * Mathf.Lerp(.08f, ringSize, t));
            }
        }

        void OnDestroy()
        {
            if (contactMaterial) Destroy(contactMaterial);
            if (impact) Destroy(impact);
            if (crumble) Destroy(crumble);
        }
    }
}
