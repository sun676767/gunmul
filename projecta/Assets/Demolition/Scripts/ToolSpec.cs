using UnityEngine;

namespace BombWorld
{
    [CreateAssetMenu(menuName = "Bomb World/Tool")]
    public sealed class ToolSpec : ScriptableObject
    {
        public string id;
        public string title;
        public string description;
        [Min(0)] public int price;
        [Min(1)] public float damage;
        [Min(0)] public float radius;
        [Min(0.05f)] public float interval;
        public Color accent = Color.white;
    }
}
