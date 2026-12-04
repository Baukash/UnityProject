using UnityEngine;

namespace Blinkstrike
{
    public static class RayUtil
    {
        private static readonly RaycastHit[] Buffer = new RaycastHit[32];

        public static bool Cast(Vector3 origin, Vector3 direction, float range, Transform ignoreRoot, out RaycastHit result)
        {
            int count = Physics.RaycastNonAlloc(
                origin, direction, Buffer, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            float best = float.MaxValue;
            bool found = false;
            result = default;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Buffer[i];
                if (ignoreRoot != null && hit.collider.transform.IsChildOf(ignoreRoot)) continue;

                if (hit.distance < best)
                {
                    best = hit.distance;
                    result = hit;
                    found = true;
                }
            }

            return found;
        }
    }
}
