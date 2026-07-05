using UnityEngine;
using UnityEngine.InputSystem;

using JamUnity.Core.Native;

namespace JamUnity.Core.Input
{
    public class InputAdapter : MonoBehaviour
    {
        [SerializeField] private Transform yawSource;

        private void Awake()
        {
            CacheDependencies();
        }

        private void OnValidate()
        {
            CacheDependencies();
        }

        private void CacheDependencies()
        {
            if (yawSource == null)
                yawSource = transform;
        }
    
        public CoreNative.InputCommand BuildCommand(uint commandEpoch, float deltaTime)
        {
            _ = deltaTime;
    
            uint inputFlags = (uint)CoreNative.eInputFlag.None;
    
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed)            inputFlags |= (uint)CoreNative.eInputFlag.Backward;
                if (Keyboard.current.sKey.isPressed)            inputFlags |= (uint)CoreNative.eInputFlag.Forward;
                if (Keyboard.current.aKey.isPressed)            inputFlags |= (uint)CoreNative.eInputFlag.Left;
                if (Keyboard.current.dKey.isPressed)            inputFlags |= (uint)CoreNative.eInputFlag.Right;
    
                if (Keyboard.current.spaceKey.isPressed)        inputFlags |= (uint)CoreNative.eInputFlag.Jump;
                if (Keyboard.current.leftShiftKey.isPressed)    inputFlags |= (uint)CoreNative.eInputFlag.Sprint;
                if (Keyboard.current.eKey.isPressed)            inputFlags |= (uint)CoreNative.eInputFlag.Run;
                if (Keyboard.current.qKey.isPressed)            inputFlags |= (uint)CoreNative.eInputFlag.Dash;
                if (Keyboard.current.cKey.isPressed)            inputFlags |= (uint)CoreNative.eInputFlag.Crouch;
                if (Keyboard.current.zKey.isPressed)            inputFlags |= (uint)CoreNative.eInputFlag.Prone;
            }
    
            float facingYaw = yawSource.eulerAngles.y * Mathf.Deg2Rad;

            return new CoreNative.InputCommand
            {
                inputFlags   = inputFlags,
                commandEpoch = commandEpoch,
                facingYaw    = facingYaw,
                facingPitch  = 0.0f
            };
        }
    }

} // namespace JamUnity.Core.Input
