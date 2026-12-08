using UnityEngine;

namespace Game {
    public class PlantasonCameraFollow : MonoBehaviour {
        [SerializeField, Min(0.1f)] private float sharpness = 6f;

        private Transform target;
        private Vector3 previousTarget;
        private Vector3 offset = new Vector3(0f, 0f, -10f);

        public void SetTarget(Transform followTarget) {
            target = followTarget;
            if (target == null) return;
            previousTarget = target.position;
            transform.position = previousTarget + offset;
        }

        private void LateUpdate() {
            float deltaTime = Time.deltaTime;
            if (target == null || deltaTime <= 0f) return;

            Vector3 current = target.position;
            Vector3 velocity = (current - previousTarget) / deltaTime;
            Vector3 lag = previousTarget + offset - transform.position;

            // exact smoothing for a moving target: the lag does not depend on frame time
            float decay = Mathf.Exp(-sharpness * deltaTime);
            lag = lag * decay + velocity / sharpness * (1f - decay);

            transform.position = current + offset - lag;
            previousTarget = current;
        }
    }
}