using UnityEngine;
using JamUnity.Actor.Runtime;

namespace JamUnity.World.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(WorldPresenter), typeof(ActorManager))]
    [AddComponentMenu("JamUnity/World/World Root")]
    public sealed class WorldRoot : MonoBehaviour
    {
        [SerializeField] private WorldPresenter worldPresenter;
        [SerializeField] private ActorManager   actorManager;
        [SerializeField] private Transform      runtimeActorsRoot;
        [SerializeField] private Transform      levelActorsRoot;
    
        public WorldPresenter WorldPresenter      => worldPresenter;
        public ActorManager   ActorManager        => actorManager;
        public Transform      RuntimeActorsRoot   => runtimeActorsRoot != null ? runtimeActorsRoot : transform;
        public Transform      LevelActorsRoot     => levelActorsRoot != null ? levelActorsRoot : transform;
        public bool           IsRuntimeReady      => worldPresenter != null && actorManager != null;
    
        private void OnValidate()
        {
            if (worldPresenter == null)
                worldPresenter = GetComponent<WorldPresenter>();
    
            if (actorManager == null)
                actorManager = GetComponent<ActorManager>();
    
            if (actorManager == null)
                actorManager = gameObject.AddComponent<ActorManager>();
    
            if (runtimeActorsRoot == null)
                runtimeActorsRoot = FindDirectChild("RuntimeActors");
    
            if (levelActorsRoot == null)
                levelActorsRoot = FindDirectChild("LevelActors");
        }
    
        private Transform FindDirectChild(string childName)
        {
            Transform child = transform.Find(childName);
            return child != null ? child : transform;
        }
    }

} // namespace JamUnity.World.Runtime

