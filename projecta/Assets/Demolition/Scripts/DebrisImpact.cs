using UnityEngine;

namespace BombWorld
{
    public sealed class DebrisImpact : MonoBehaviour
    {
        DemolitionYard yard;
        int shot, generation;
        bool armed;

        public void Arm(DemolitionYard owner, int shotId, int depth)
        {
            yard = owner;
            shot = shotId;
            generation = depth;
            armed = depth == 1 || depth == 2;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!armed || collision.contactCount == 0 || !collision.collider.TryGetComponent(out BuildingPiece part)
                || part.Health <= 0) return;
            var contact = collision.GetContact(0);
            float speed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal));
            if (speed < yard.catalog.minimumImpactSpeed) return;
            float impulse = Mathf.Abs(Vector3.Dot(collision.impulse, contact.normal));
            float damage = Mathf.Min(yard.catalog.maximumImpactDamage, .5f * impulse * speed * yard.catalog.energyToDamage);
            if (damage < 1) return;
            armed = false;
            yard.FragmentHit(part, damage, contact.point, -contact.normal, shot, generation);
        }
    }
}
