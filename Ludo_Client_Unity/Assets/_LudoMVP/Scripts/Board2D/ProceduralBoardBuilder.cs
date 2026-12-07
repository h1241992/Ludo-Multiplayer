using System.Collections.Generic;
using UnityEngine;

namespace Ludo.Board2D
{
    public class ProceduralBoardBuilder : MonoBehaviour
    {
        public const float TileSize = 0.65f;
        public const float BasePawnScale = TileSize * 0.72f;

        public static readonly Color RedColor = new(0.92f, 0.22f, 0.22f);
        public static readonly Color GreenColor = new(0.18f, 0.75f, 0.32f);
        public static readonly Color YellowColor = new(0.98f, 0.78f, 0.12f);
        public static readonly Color BlueColor = new(0.15f, 0.52f, 0.95f);
        public static readonly Color TrackWhite = new(0.96f, 0.96f, 0.98f);
        public static readonly Color StarColor = new(1.0f, 0.82f, 0.15f);

        [SerializeField] private WaypointResolver _resolver;
        [SerializeField] private BoardOrientationController _orientationController;
        [SerializeField] private TokenMovementAnimator _movementAnimator;

        public List<TokenController2D> AllTokens = new();

        public void BuildBoard(Transform boardRoot)
        {
            if (_resolver == null) _resolver = gameObject.AddComponent<WaypointResolver>();
            if (_orientationController == null) _orientationController = gameObject.AddComponent<BoardOrientationController>();
            if (_movementAnimator == null) _movementAnimator = gameObject.AddComponent<TokenMovementAnimator>();
            _movementAnimator.SetWaypointResolver(_resolver);

            // Generate high-fidelity procedural sprites
            var trackTileSprite = BoardSpriteGenerator.CreateRoundedSquareSprite(64, 8, TrackWhite, new Color(0.25f, 0.28f, 0.35f, 0.45f), 2);
            var starTileSprite = BoardSpriteGenerator.CreateStarTileSprite(TrackWhite, StarColor, 128);

            var redSpawnSprite = BoardSpriteGenerator.CreateArrowTileSprite(RedColor, Color.white, 0, 128);
            var greenSpawnSprite = BoardSpriteGenerator.CreateArrowTileSprite(GreenColor, Color.white, 1, 128);
            var yellowSpawnSprite = BoardSpriteGenerator.CreateArrowTileSprite(YellowColor, Color.white, 2, 128);
            var blueSpawnSprite = BoardSpriteGenerator.CreateArrowTileSprite(BlueColor, Color.white, 3, 128);

            var centerFinishSprite = BoardSpriteGenerator.CreateCenterHomeSprite(RedColor, GreenColor, YellowColor, BlueColor, 256);
            var boardFrameSprite = BoardSpriteGenerator.CreateRoundedSquareSprite(512, 36, new Color(0.10f, 0.12f, 0.16f), new Color(0.22f, 0.26f, 0.34f), 8);

            var ringSprite = BoardSpriteGenerator.CreateSelectionRingSprite(128);
            var arrowSprite = BoardSpriteGenerator.CreateSelectionArrowSprite(new Color(1f, 0.90f, 0.22f), 64);

            Color[] seatColors = new[] { RedColor, GreenColor, YellowColor, BlueColor };
            Sprite[] pawnSprites = new Sprite[4];
            for (int s = 0; s < 4; s++)
            {
                pawnSprites[s] = BoardSpriteGenerator.CreatePawnSprite(seatColors[s], 128);
            }

            // Container transforms
            var waypointsParent = new GameObject("Waypoints").transform;
            waypointsParent.SetParent(boardRoot, false);

            var mainTrackParent = new GameObject("MainTrack").transform;
            mainTrackParent.SetParent(waypointsParent, false);

            var yardsParent = new GameObject("Yards").transform;
            yardsParent.SetParent(waypointsParent, false);

            var homeParent = new GameObject("HomeStretches").transform;
            homeParent.SetParent(waypointsParent, false);

            var tokensParent = new GameObject("TokensContainer").transform;
            tokensParent.SetParent(boardRoot, false);

            var visualTilesParent = new GameObject("VisualBoardTiles").transform;
            visualTilesParent.SetParent(boardRoot, false);

            // 0. Board Table Mat / Outer Frame
            var frameGo = new GameObject("BoardFrameBacking");
            frameGo.transform.SetParent(visualTilesParent, false);
            frameGo.transform.position = Vector3.zero;
            frameGo.transform.localScale = Vector3.one * (TileSize * 15.6f);
            var frameSr = frameGo.AddComponent<SpriteRenderer>();
            frameSr.sprite = boardFrameSprite;
            frameSr.sortingOrder = -10;

            // 1. Build Yard Waypoints & Background Bases
            BuildYard(0, "RedYard", new Vector2(-4.5f, -4.5f), RedColor, yardsParent, visualTilesParent);
            BuildYard(1, "GreenYard", new Vector2(-4.5f, 4.5f), GreenColor, yardsParent, visualTilesParent);
            BuildYard(2, "YellowYard", new Vector2(4.5f, 4.5f), YellowColor, yardsParent, visualTilesParent);
            BuildYard(3, "BlueYard", new Vector2(4.5f, -4.5f), BlueColor, yardsParent, visualTilesParent);

            // 2. Build 52 Main Track Waypoints & Sprites
            var trackGridCoords = Get52TrackGridCoordinates();
            _resolver.MainTrackWaypoints = new Transform[52];

            for (int i = 0; i < 52; i++)
            {
                var coord = trackGridCoords[i];
                var pos = new Vector3(coord.x * TileSize, coord.y * TileSize, 0f);

                var wpGo = new GameObject($"Waypoint_{i:D2}");
                wpGo.transform.SetParent(mainTrackParent, false);
                wpGo.transform.position = pos;
                _resolver.MainTrackWaypoints[i] = wpGo.transform;

                // Visual tile
                var tileGo = new GameObject($"Tile_{i:D2}");
                tileGo.transform.SetParent(visualTilesParent, false);
                tileGo.transform.position = pos;
                tileGo.transform.localScale = Vector3.one * TileSize;
                var sr = tileGo.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 0;

                // Color coding & icons
                if (i == 0) sr.sprite = redSpawnSprite;
                else if (i == 13) sr.sprite = greenSpawnSprite;
                else if (i == 26) sr.sprite = yellowSpawnSprite;
                else if (i == 39) sr.sprite = blueSpawnSprite;
                else if (i == 8 || i == 21 || i == 34 || i == 47) sr.sprite = starTileSprite;
                else sr.sprite = trackTileSprite;
            }

            // 3. Build Colored Home Stretches
            BuildHomeStretch(0, RedColor, homeParent, visualTilesParent);
            BuildHomeStretch(1, GreenColor, homeParent, visualTilesParent);
            BuildHomeStretch(2, YellowColor, homeParent, visualTilesParent);
            BuildHomeStretch(3, BlueColor, homeParent, visualTilesParent);

            // 4. Center Home Finish (3x3 tiles, 4 colored triangles converging to gold star)
            var finishTile = new GameObject("CenterFinishTile");
            finishTile.transform.SetParent(visualTilesParent, false);
            finishTile.transform.position = Vector3.zero;
            var finishSr = finishTile.AddComponent<SpriteRenderer>();
            finishSr.sprite = centerFinishSprite;
            finishTile.transform.localScale = Vector3.one * (TileSize * 3.0f);
            finishSr.sortingOrder = 1;

            // 5. Instantiate 16 Token Controllers (4 colors x 4 tokens)
            AllTokens.Clear();

            for (int seat = 0; seat < 4; seat++)
            {
                var yardWps = _resolver.GetYardArray(seat);
                for (int t = 0; t < 4; t++)
                {
                    var tokenGo = new GameObject($"Token_S{seat}_T{t}");
                    tokenGo.transform.SetParent(tokensParent, false);

                    if (yardWps != null && t < yardWps.Length && yardWps[t] != null)
                    {
                        tokenGo.transform.position = yardWps[t].position;
                    }

                    // Pawn SpriteRenderer
                    var pawnGo = new GameObject("PawnSprite");
                    pawnGo.transform.SetParent(tokenGo.transform, false);
                    var pawnSr = pawnGo.AddComponent<SpriteRenderer>();
                    pawnSr.sprite = pawnSprites[seat];
                    pawnSr.sortingOrder = 20;

                    // CircleCollider2D on root (generous radius covering full pawn + pedestal)
                    var col = tokenGo.AddComponent<CircleCollider2D>();
                    col.radius = 1.15f;
                    col.enabled = false;

                    // Highlight Ring child
                    var ringGo = new GameObject("HighlightRing");
                    ringGo.transform.SetParent(tokenGo.transform, false);
                    var ringSr = ringGo.AddComponent<SpriteRenderer>();
                    ringSr.sprite = ringSprite;
                    ringSr.sortingOrder = 18;
                    ringGo.transform.localScale = Vector3.one * 1.35f;
                    ringGo.SetActive(false);

                    // Selection Arrow child (bouncing arrow indicator)
                    var arrowGo = new GameObject("SelectionArrow");
                    arrowGo.transform.SetParent(tokenGo.transform, false);
                    var arrowSr = arrowGo.AddComponent<SpriteRenderer>();
                    arrowSr.sprite = arrowSprite;
                    arrowSr.sortingOrder = 25;
                    arrowGo.transform.localPosition = new Vector3(0, 0.6f, 0);
                    arrowGo.transform.localScale = Vector3.one * 0.85f;
                    arrowGo.SetActive(false);

                    // TokenController2D
                    var controller = tokenGo.AddComponent<TokenController2D>();
                    controller.BindComponents(pawnSr, col, ringGo, arrowGo);
                    controller.Initialize(seat, t, seatColors[seat], pawnSprites[seat], ringSprite, arrowSprite);
                    controller.SetBaseScale(Vector3.one * BasePawnScale);

                    AllTokens.Add(controller);
                }
            }
        }

        private void BuildYard(
            int seatIndex,
            string name,
            Vector2 centerGrid,
            Color color,
            Transform parent,
            Transform visualParent)
        {
            var yardRoot = new GameObject(name).transform;
            yardRoot.SetParent(parent, false);

            var yardBaseSprite = BoardSpriteGenerator.CreateRoundedSquareSprite(256, 30, color, new Color(0.12f, 0.12f, 0.15f, 0.45f), 4);
            var innerPlateSprite = BoardSpriteGenerator.CreateRoundedSquareSprite(256, 22, new Color(0.96f, 0.96f, 0.98f), new Color(color.r * 0.6f, color.g * 0.6f, color.b * 0.6f, 0.8f), 4);
            var spotSprite = BoardSpriteGenerator.CreateRoundedSquareSprite(128, 64, color, Color.white, 5);

            // 1. Yard Outer Base (6x6 tiles)
            var baseGo = new GameObject($"{name}_Base");
            baseGo.transform.SetParent(visualParent, false);
            baseGo.transform.position = new Vector3(centerGrid.x * TileSize, centerGrid.y * TileSize, 0f);
            baseGo.transform.localScale = Vector3.one * (TileSize * 5.95f);
            var baseSr = baseGo.AddComponent<SpriteRenderer>();
            baseSr.sprite = yardBaseSprite;
            baseSr.sortingOrder = -2;

            // 2. Yard Inner White Plate (4.5x4.5 tiles)
            var innerGo = new GameObject($"{name}_InnerPlate");
            innerGo.transform.SetParent(visualParent, false);
            innerGo.transform.position = new Vector3(centerGrid.x * TileSize, centerGrid.y * TileSize, 0f);
            innerGo.transform.localScale = Vector3.one * (TileSize * 4.45f);
            var innerSr = innerGo.AddComponent<SpriteRenderer>();
            innerSr.sprite = innerPlateSprite;
            innerSr.sortingOrder = -1;

            // 3. 4 Pedestal circular spots
            var wps = new Transform[4];
            Vector2[] spotOffsets = new[]
            {
                new Vector2(-1.0f, -1.0f),
                new Vector2(1.0f, -1.0f),
                new Vector2(-1.0f, 1.0f),
                new Vector2(1.0f, 1.0f)
            };

            for (int i = 0; i < 4; i++)
            {
                var spot = centerGrid + spotOffsets[i];
                var pos = new Vector3(spot.x * TileSize, spot.y * TileSize, 0f);

                var spotGo = new GameObject($"YardSpot_{i}");
                spotGo.transform.SetParent(yardRoot, false);
                spotGo.transform.position = pos;
                wps[i] = spotGo.transform;

                // Visual pedestal circle
                var spotVisual = new GameObject($"YardSpot_{i}_Visual");
                spotVisual.transform.SetParent(visualParent, false);
                spotVisual.transform.position = pos;
                var spotSr = spotVisual.AddComponent<SpriteRenderer>();
                spotSr.sprite = spotSprite;
                spotVisual.transform.localScale = Vector3.one * (TileSize * 1.15f);
                spotSr.sortingOrder = 0;
            }

            switch (seatIndex)
            {
                case 0: _resolver.YardWaypointsSeat0 = wps; break;
                case 1: _resolver.YardWaypointsSeat1 = wps; break;
                case 2: _resolver.YardWaypointsSeat2 = wps; break;
                case 3: _resolver.YardWaypointsSeat3 = wps; break;
            }
        }

        private void BuildHomeStretch(
            int seatIndex,
            Color color,
            Transform parent,
            Transform visualParent)
        {
            var homeRoot = new GameObject($"HomeStretch_Seat{seatIndex}").transform;
            homeRoot.SetParent(parent, false);

            var homeTileSprite = BoardSpriteGenerator.CreateRoundedSquareSprite(64, 8, color, new Color(0.15f, 0.15f, 0.15f, 0.35f), 2);
            var wps = new Transform[6];

            for (int step = 0; step < 5; step++)
            {
                Vector2 gridPos = (seatIndex switch
                {
                    0 => new Vector2(0, -6 + step),
                    1 => new Vector2(-6 + step, 0),
                    2 => new Vector2(0, 6 - step),
                    3 => new Vector2(6 - step, 0),
                    _ => Vector2.zero
                });

                var pos = new Vector3(gridPos.x * TileSize, gridPos.y * TileSize, 0f);

                var stepGo = new GameObject($"HomeStep_{step}");
                stepGo.transform.SetParent(homeRoot, false);
                stepGo.transform.position = pos;
                wps[step] = stepGo.transform;

                var visualGo = new GameObject($"HomeStep_{step}_Visual");
                visualGo.transform.SetParent(visualParent, false);
                visualGo.transform.position = pos;
                visualGo.transform.localScale = Vector3.one * TileSize;
                var sr = visualGo.AddComponent<SpriteRenderer>();
                sr.sprite = homeTileSprite;
                sr.sortingOrder = 2;
            }

            // Step 5: Center triangle / step 56
            var centerGo = new GameObject("HomeStep_5_Center");
            centerGo.transform.SetParent(homeRoot, false);
            centerGo.transform.position = Vector3.zero;
            wps[5] = centerGo.transform;

            switch (seatIndex)
            {
                case 0: _resolver.HomeStretchSeat0 = wps; break;
                case 1: _resolver.HomeStretchSeat1 = wps; break;
                case 2: _resolver.HomeStretchSeat2 = wps; break;
                case 3: _resolver.HomeStretchSeat3 = wps; break;
            }
        }

        private static Vector2Int[] Get52TrackGridCoordinates()
        {
            var coords = new Vector2Int[52];
            int idx = 0;

            // 0..4: Red starting track heading UP (col -1, rows -6 to -2)
            for (int r = -6; r <= -2; r++) coords[idx++] = new Vector2Int(-1, r);

            // 5..10: heading LEFT into green arm (row -1, cols -2 down to -7)
            for (int c = -2; c >= -7; c--) coords[idx++] = new Vector2Int(c, -1);

            // 11: turn tile (col -7, row 0)
            coords[idx++] = new Vector2Int(-7, 0);

            // 12: corner (col -7, row 1)
            coords[idx++] = new Vector2Int(-7, 1);

            // 13..17: heading RIGHT from Green spawn (row 1, cols -6 to -2)
            for (int c = -6; c <= -2; c++) coords[idx++] = new Vector2Int(c, 1);

            // 18..23: heading UP into yellow arm (col -1, rows 2 to 7)
            for (int r = 2; r <= 7; r++) coords[idx++] = new Vector2Int(-1, r);

            // 24: turn tile (col 0, row 7)
            coords[idx++] = new Vector2Int(0, 7);

            // 25: corner (col 1, row 7)
            coords[idx++] = new Vector2Int(1, 7);

            // 26..30: heading DOWN from Yellow spawn (col 1, rows 6 down to 2)
            for (int r = 6; r >= 2; r--) coords[idx++] = new Vector2Int(1, r);

            // 31..36: heading RIGHT into blue arm (row 1, cols 2 to 7)
            for (int c = 2; c <= 7; c++) coords[idx++] = new Vector2Int(c, 1);

            // 37: turn tile (col 7, row 0)
            coords[idx++] = new Vector2Int(7, 0);

            // 38: corner (col 7, row -1)
            coords[idx++] = new Vector2Int(7, -1);

            // 39..43: heading LEFT from Blue spawn (row -1, cols 6 down to 2)
            for (int c = 6; c >= 2; c--) coords[idx++] = new Vector2Int(c, -1);

            // 44..49: heading DOWN into red arm (col 1, rows -2 down to -7)
            for (int r = -2; r >= -7; r--) coords[idx++] = new Vector2Int(1, r);

            // 50: turn tile (col 0, row -7)
            coords[idx++] = new Vector2Int(0, -7);

            // 51: last tile before Red spawn (col -1, row -7)
            coords[idx++] = new Vector2Int(-1, -7);

            return coords;
        }
    }
}
