using UnityEngine;

using JamUnity.Core.Network;
using JamUnity.Core.Input;
using JamUnity.World.Runtime;

namespace JamUnity.Client.Runtime
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkDriver), typeof(WorldManager), typeof(InputAdapter))]
    [AddComponentMenu("JamUnity/Runtime/Client Root")]
    public sealed class ClientRoot : MonoBehaviour
    {
        [SerializeField] private NetworkDriver networkDriver;
        [SerializeField] private WorldManager  worldManager;
        [SerializeField] private InputAdapter  inputAdapter;
    
        public NetworkDriver NetworkDriver => networkDriver;
        public WorldManager  WorldManager  => worldManager;
        public InputAdapter  InputAdapter  => inputAdapter;
    
        private void OnValidate()
        {
            if (networkDriver == null)
                networkDriver = GetComponent<NetworkDriver>();
    
            if (worldManager == null)
                worldManager = GetComponent<WorldManager>();
    
            if (inputAdapter == null)
                inputAdapter = GetComponent<InputAdapter>();
        }
    }
    
} // namespace JamUnity.Client.Runtime


