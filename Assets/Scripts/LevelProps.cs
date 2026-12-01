using UnityEngine;

namespace BalanceBall
{
    public sealed class LevelProps : MonoBehaviour
    {
        private Rigidbody[] bodies;
        private Pose[] startingPoses;

        internal void Restore()
        {
            if (bodies == null)
            {
                bodies = GetComponentsInChildren<Rigidbody>(true);
                startingPoses = new Pose[bodies.Length];
                for (int i = 0; i < bodies.Length; i++)
                    startingPoses[i] = new Pose(bodies[i].position, bodies[i].rotation);
            }

            for (int i = 0; i < bodies.Length; i++)
            {
                Rigidbody body = bodies[i];
                body.gameObject.SetActive(true);
                body.position = startingPoses[i].position;
                body.rotation = startingPoses[i].rotation;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        private void FixedUpdate()
        {
            if (bodies == null)
                return;
            for (int i = 0; i < bodies.Length; i++)
            {
                Rigidbody body = bodies[i];
                if (body.gameObject.activeSelf && body.position.y < startingPoses[i].position.y - 8f)
                    body.gameObject.SetActive(false);
            }
        }
    }
}
