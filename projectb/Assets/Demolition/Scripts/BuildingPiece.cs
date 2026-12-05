using UnityEngine;

namespace BombWorld
{
    public enum PieceType { Column, Facade, Slab }

    public sealed class BuildingPiece : MonoBehaviour
    {
        public PieceType type;
        public float strength = 1;
        public Renderer surface;
        public int Floor { get; private set; }
        public int Index { get; private set; }
        public float Maximum { get; private set; }
        public float Health { get; private set; }
        public Collider Shape { get; private set; }
        MaterialPropertyBlock paint;
        Color original;
        float flashUntil;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Awake() => enabled = false;

        public void SetUp(int floor, int index, float maximum, float saved)
        {
            Floor = floor;
            Index = index;
            Maximum = maximum;
            Shape = GetComponent<Collider>();
            paint = new MaterialPropertyBlock();
            original = surface.sharedMaterial.GetColor(BaseColor);
            Health = Mathf.Clamp(saved, 0, Maximum);
            Repaint(false);
            enabled = false;
        }

        public void Hit(float amount)
        {
            Health = Mathf.Max(0, Health - amount);
            flashUntil = Time.time + .08f;
            Repaint(true);
            enabled = true;
        }

        void Update()
        {
            if (Time.time < flashUntil) return;
            Repaint(false);
            enabled = false;
        }

        void Repaint(bool flash)
        {
            var worn = Color.Lerp(original, new Color(.23f, .17f, .14f), 1 - Health / Maximum);
            paint.SetColor(BaseColor, flash ? new Color(1, .87f, .53f) : worn);
            surface.SetPropertyBlock(paint);
        }

        public void Release()
        {
            Health = 0;
            Shape.enabled = false;
            enabled = false;
            Repaint(false);
        }
    }
}
