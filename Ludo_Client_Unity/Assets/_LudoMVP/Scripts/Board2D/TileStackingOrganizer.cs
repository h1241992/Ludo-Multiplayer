using System.Collections.Generic;
using UnityEngine;

namespace Ludo.Board2D
{
    public class TileStackingOrganizer : MonoBehaviour
    {
        private static readonly Vector2[] TwoTokenOffsets = new Vector2[]
        {
            new Vector2(-0.12f, 0f),
            new Vector2(0.12f, 0f)
        };

        private static readonly Vector2[] ThreeTokenOffsets = new Vector2[]
        {
            new Vector2(-0.12f, -0.10f),
            new Vector2(0.12f, -0.10f),
            new Vector2(0f, 0.12f)
        };

        private static readonly Vector2[] FourTokenOffsets = new Vector2[]
        {
            new Vector2(-0.12f, -0.12f),
            new Vector2(0.12f, -0.12f),
            new Vector2(-0.12f, 0.12f),
            new Vector2(0.12f, 0.12f)
        };

        /// <summary>
        /// Reorganizes local scale and micro-offsets for tokens sharing identical waypoints.
        /// </summary>
        public static void ReorganizeTokensOnWaypoint(Transform waypoint, List<TokenController2D> tokens)
        {
            if (waypoint == null || tokens == null || tokens.Count == 0) return;

            int count = tokens.Count;

            float baseScale = ProceduralBoardBuilder.BasePawnScale;

            if (count == 1)
            {
                var token = tokens[0];
                token.transform.position = waypoint.position;
                token.SetBaseScale(Vector3.one * baseScale);
                if (token.PawnRenderer != null) token.PawnRenderer.sortingOrder = 20;
                return;
            }

            float scaleMultiplier = count switch
            {
                2 => 0.72f,
                3 => 0.62f,
                _ => 0.52f
            };
            float finalScale = baseScale * scaleMultiplier;

            var offsets = count switch
            {
                2 => TwoTokenOffsets,
                3 => ThreeTokenOffsets,
                _ => FourTokenOffsets
            };

            for (int i = 0; i < count; i++)
            {
                var token = tokens[i];
                var offset = (i < offsets.Length) ? offsets[i] : offsets[i % offsets.Length];
                token.transform.position = waypoint.position + new Vector3(offset.x * ProceduralBoardBuilder.TileSize, offset.y * ProceduralBoardBuilder.TileSize, 0f);
                token.SetBaseScale(new Vector3(finalScale, finalScale, 1f));

                if (token.PawnRenderer != null)
                {
                    token.PawnRenderer.sortingOrder = 20 + i;
                }
            }
        }

        /// <summary>
        /// Groups all tokens by their current waypoint and applies coexistence stacking.
        /// </summary>
        public static void ReorganizeAll(WaypointResolver resolver, TokenController2D[] allTokens)
        {
            if (resolver == null || allTokens == null) return;

            var waypointGroups = new Dictionary<Transform, List<TokenController2D>>();

            foreach (var token in allTokens)
            {
                if (token == null) continue;

                var wp = resolver.GetWaypointTransform(token.SeatIndex, token.TokenId, token.CurrentRelativeStep);
                if (wp == null) continue;

                if (!waypointGroups.TryGetValue(wp, out var list))
                {
                    list = new List<TokenController2D>();
                    waypointGroups[wp] = list;
                }
                list.Add(token);
            }

            foreach (var kvp in waypointGroups)
            {
                ReorganizeTokensOnWaypoint(kvp.Key, kvp.Value);
            }
        }
    }
}

