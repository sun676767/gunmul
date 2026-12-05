using System.Collections.Generic;
using UnityEngine;

namespace BombWorld
{
    [DisallowMultipleComponent]
    public sealed class ModularBuilding : MonoBehaviour
    {
        public bool debrisDamage = true;
        public bool showCombos = true;
        public bool useStageDesign = true;
        readonly List<BuildingPiece> authored = new();

        public void BeginAssembly()
        {
            authored.Clear();
            foreach (Transform child in transform)
                if (child.TryGetComponent(out BuildingPiece piece)) authored.Add(piece);
        }

        public BuildingPiece Place(BuildingPiece prefab, StageDesign design, int floor, int count,
            Vector3 position, int angle)
        {
            // Match authored modules by type and local slot. Hierarchy order is immaterial.
            BuildingPiece part = null;
            float nearest = .15f * .15f;
            foreach (var candidate in authored)
            {
                if (candidate.type != prefab.type) continue;
                float distance = (candidate.transform.localPosition - position).sqrMagnitude;
                if (distance > nearest) continue;
                nearest = distance;
                part = candidate;
            }
            if (part != null) authored.Remove(part);
            else part = Instantiate(prefab, transform);
            Vector2 width = Vector2.one;
            float shift = 0;
            if (useStageDesign && design != null)
            {
                float t = count > 1 ? (float)floor / (count - 1) : 0;
                width = design.footprint;
                switch (design.plan)
                {
                    case FloorPlan.Setback: if (floor >= (count + 1) / 2) width *= .72f; break;
                    case FloorPlan.Offset: shift = .9f * t; width.x *= 1 - .16f * t; break;
                    case FloorPlan.Taper: width *= 1 - .34f * t; break;
                }
                if (design.cladding)
                {
                    var skin = part.type == PieceType.Slab ? part.surface :
                        part.type == PieceType.Facade ? part.transform.Find("Spandrel")?.GetComponent<Renderer>() : null;
                    if (skin) skin.sharedMaterial = design.cladding;
                }
            }
            bool swap = angle % 180 != 0;
            part.transform.localScale = new Vector3(swap ? width.y : width.x, 1, swap ? width.x : width.y);
            part.transform.localPosition = new Vector3(position.x * width.x + shift,position.y,position.z * width.y);
            part.transform.localRotation = Quaternion.Euler(0,angle,0);
            return part;
        }

        public void EndAssembly()
        {
            foreach (var extra in authored) extra.gameObject.SetActive(false);
            authored.Clear();
        }
    }
}
