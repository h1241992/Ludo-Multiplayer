using System;
using UnityEngine;

namespace Ludo.Board2D
{
    public class WaypointResolver : MonoBehaviour
    {
        public static readonly int[] SeatOffsets = new int[] { 0, 13, 26, 39 };

        [Header("Main Track Waypoints (52)")]
        public Transform[] MainTrackWaypoints = new Transform[52];

        [Header("Yard Waypoints (4 Seats x 4 Tokens)")]
        public Transform[] YardWaypointsSeat0 = new Transform[4]; // Red
        public Transform[] YardWaypointsSeat1 = new Transform[4]; // Green
        public Transform[] YardWaypointsSeat2 = new Transform[4]; // Yellow
        public Transform[] YardWaypointsSeat3 = new Transform[4]; // Blue

        [Header("Home Stretch Waypoints (4 Seats x 6 Steps)")]
        public Transform[] HomeStretchSeat0 = new Transform[6]; // Red (51-56)
        public Transform[] HomeStretchSeat1 = new Transform[6]; // Green
        public Transform[] HomeStretchSeat2 = new Transform[6]; // Yellow
        public Transform[] HomeStretchSeat3 = new Transform[6]; // Blue

        /// <summary>
        /// Deterministically maps (seatIndex, tokenId, relativeStep) to the target Transform.
        /// -1 -> Yard
        /// 0..50 -> Main Track (offset applied)
        /// 51..56 -> Home Stretch (0..5)
        /// </summary>
        public Transform GetWaypointTransform(int seatIndex, int tokenId, int relativeStep)
        {
            if (relativeStep == -1)
            {
                var yard = GetYardArray(seatIndex);
                if (yard != null && tokenId >= 0 && tokenId < yard.Length)
                {
                    return yard[tokenId];
                }
                return null;
            }

            if (relativeStep >= 0 && relativeStep <= 50)
            {
                int globalIndex = (relativeStep + SeatOffsets[seatIndex]) % 52;
                if (MainTrackWaypoints != null && globalIndex < MainTrackWaypoints.Length)
                {
                    return MainTrackWaypoints[globalIndex];
                }
                return null;
            }

            if (relativeStep >= 51 && relativeStep <= 56)
            {
                int homeIndex = relativeStep - 51;
                var home = GetHomeStretchArray(seatIndex);
                if (home != null && homeIndex >= 0 && homeIndex < home.Length)
                {
                    return home[homeIndex];
                }
                return null;
            }

            return null;
        }

        public Transform[] GetYardArray(int seatIndex)
        {
            switch (seatIndex)
            {
                case 0: return YardWaypointsSeat0;
                case 1: return YardWaypointsSeat1;
                case 2: return YardWaypointsSeat2;
                case 3: return YardWaypointsSeat3;
                default: return null;
            }
        }

        public Transform[] GetHomeStretchArray(int seatIndex)
        {
            switch (seatIndex)
            {
                case 0: return HomeStretchSeat0;
                case 1: return HomeStretchSeat1;
                case 2: return HomeStretchSeat2;
                case 3: return HomeStretchSeat3;
                default: return null;
            }
        }
    }
}

