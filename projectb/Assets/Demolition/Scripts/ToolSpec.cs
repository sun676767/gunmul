using UnityEngine;

namespace BombWorld
{
    [CreateAssetMenu(menuName = "Bomb World/Tool")]
    public sealed class ToolSpec : ScriptableObject
    {
        public string id;
        public string title;
        public string description;

        [Header("Base Stats (Level 1)")]
        [Min(0)] public int price;
        [Min(1)] public float damage;
        [Min(0)] public float radius;
        [Min(0.05f)] public float interval;
        public Color accent = Color.white;

        [Header("Level Scaling")]
        [Min(1)] public int level = 1;
        [Min(0)] public float damageGrowthPerLevel = 0.25f;
        [Min(0)] public float priceGrowthPerLevel = 0.5f;
        [Min(0)] public float radiusGrowthPerLevel = 0.1f;
        [Range(0, 0.5f)] public float cooldownReductionPerLevel = 0.05f;

        // 특정 레벨(targetLevel) 기준 스탯 계산 메서드
        public int GetPrice(int targetLevel) =>
            Mathf.RoundToInt(price * (1f + (Mathf.Max(1, targetLevel) - 1) * priceGrowthPerLevel));

        public float GetDamage(int targetLevel) =>
            damage * (1f + (Mathf.Max(1, targetLevel) - 1) * damageGrowthPerLevel);

        public float GetRadius(int targetLevel) =>
            radius > 0 ? radius * (1f + (Mathf.Max(1, targetLevel) - 1) * radiusGrowthPerLevel) : 0f;

        public float GetInterval(int targetLevel) =>
            Mathf.Max(0.05f, interval * Mathf.Pow(1f - cooldownReductionPerLevel, Mathf.Max(1, targetLevel) - 1));

        // 기본(에셋 설정) 레벨 기준 프로퍼티
        public int Level => Mathf.Max(1, level);
        public int Price => GetPrice(Level);
        public float Damage => GetDamage(Level);
        public float Radius => GetRadius(Level);
        public float Interval => GetInterval(Level);
    }
}
