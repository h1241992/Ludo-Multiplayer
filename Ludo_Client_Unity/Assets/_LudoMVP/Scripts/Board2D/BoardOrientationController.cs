using UnityEngine;

namespace Ludo.Board2D
{
    public class BoardOrientationController : MonoBehaviour
    {
        [Header("Board Hierarchy")]
        [SerializeField] private Transform _boardRoot;

        public Transform BoardRoot => _boardRoot;

        private void Awake()
        {
            if (_boardRoot == null)
            {
                _boardRoot = transform;
            }
        }

        /// <summary>
        /// Rotates BoardRoot around Z-axis so the local player's yard is at the bottom-left,
        /// and resets token pawn rotations to Quaternion.identity so they remain upright.
        /// </summary>
        public void ApplyOrientation(int localSeatIndex, TokenController2D[] tokens)
        {
            if (_boardRoot == null) return;

            float rotationZ = localSeatIndex switch
            {
                0 => 0f,    // Red (already Bottom-Left)
                1 => 90f,   // Green (Top-Left -> Bottom-Left)
                2 => 180f,  // Yellow (Top-Right -> Bottom-Left)
                3 => 270f,  // Blue (Bottom-Right -> Bottom-Left)
                _ => 0f
            };

            _boardRoot.localEulerAngles = new Vector3(0, 0, rotationZ);

            // Counter-rotate tokens so pawn sprites never appear upside-down or sideways
            if (tokens != null)
            {
                foreach (var token in tokens)
                {
                    if (token != null)
                    {
                        token.ResetRotation();
                    }
                }
            }
        }
    }
}

