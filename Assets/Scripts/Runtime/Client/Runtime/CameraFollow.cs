using UnityEngine;

using JamUnity.World.Runtime;

namespace JamUnity.Client.Runtime
{
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private WorldPresenter   presenter;
        [SerializeField] private Vector3            offset      = new Vector3(0f, 6f, -8f);
        [SerializeField] private float              smoothSpeed = 8f;
    
        void LateUpdate()
        {
            if (presenter == null)
                presenter = ResolvePresenter();
    
            if (presenter == null)
                return;
    
            Transform target = presenter.GetLocalActorTransform();
            if (target == null)
                return;
    
            Vector3 desiredPosition = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * smoothSpeed);
            transform.LookAt(target.position + Vector3.up * 1.0f);
        }
    
        private static WorldPresenter ResolvePresenter()
        {
            WorldRoot[] roots = FindObjectsByType<WorldRoot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            WorldPresenter candidate = null;
    
            for (int i = 0; i < roots.Length; ++i)
            {
                WorldRoot root = roots[i];
                if (root == null || !root.isActiveAndEnabled || !root.gameObject.scene.isLoaded || root.WorldPresenter == null)
                    continue;
    
                if (candidate == null)
                {
                    candidate = root.WorldPresenter;
                    continue;
                }
    
                if (root.gameObject.scene.path.Replace('\\', '/').Contains("/Scenes/World", System.StringComparison.OrdinalIgnoreCase))
                    candidate = root.WorldPresenter;
            }
    
            return candidate;
        }
    }
    
} // namespace JamUnity.Client.Runtime

