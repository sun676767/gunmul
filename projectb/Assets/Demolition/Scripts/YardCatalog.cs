using TMPro;
using UnityEngine;

namespace BombWorld
{
    public enum FloorPlan { Straight, Setback, Offset, Taper }

    [System.Serializable]
    public sealed class StageDesign
    {
        [Min(1)] public int floors = 2;
        public FloorPlan plan;
        public Vector2 footprint = Vector2.one;
        public string grade;
        public Material cladding;
        [Min(1)] public float toughness = 1;
    }

    [CreateAssetMenu(menuName = "Bomb World/Yard Catalog")]
    public sealed class YardCatalog : ScriptableObject
    {
        public ToolSpec[] tools;
        public BuildingPiece column, facade, slab;
        public Material rubble, signal;
        [Header("Debris appearance")]
        [Tooltip("Optional mesh for each pooled fragment. Empty uses the default cube.")]
        public Mesh debrisMesh;
        [Tooltip("Keep the rubble material's original colors instead of tinting it per hit.")]
        public bool preserveDebrisMaterialColor;
        public TMP_FontAsset lettering;
        public string[] contracts;
        public StageDesign[] stages;
        [Header("Debris collision")]
        [Min(0)] public float minimumImpactSpeed = 2;
        [Min(0)] public float energyToDamage = 1.6f;
        [Min(0)] public float maximumImpactDamage = 65;
        [Range(0,1)] public float restitution = .48f;
        [Min(.1f)] public float comboWindow = 1.4f;
        [Min(1)] public int startingFloors = 2;
        [Min(1)] public float baseHealth = 36;
        [Min(0)] public float healthGrowth = .24f;
        [Min(0)] public int salvage = 3, completionBonus = 32;
        public StageDesign Design(int site) => stages != null && site < stages.Length ? stages[site] : null;
        public int Floors(int site) => Design(site)?.floors ?? startingFloors + site;
        public float Health(int site) => baseHealth * (1 + site * healthGrowth) * (Design(site)?.toughness ?? 1);
        public int Bonus(int site) => completionBonus + 10 * site;
    }
}
