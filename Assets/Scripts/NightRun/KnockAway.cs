using UnityEngine;

namespace NightRun
{
    /// <summary>Makes a knocked-over obstacle tumble off the roof.</summary>
    public class KnockAway : MonoBehaviour
    {
        Vector2 velocity = new Vector2(4f, 7f);

        void Update()
        {
            float dt = Time.deltaTime;
            velocity.y -= 30f * dt;
            transform.position += (Vector3)(velocity * dt);
            transform.Rotate(0f, 0f, -540f * dt);
            if (transform.position.y < -12f) gameObject.SetActive(false);
        }
    }
}
