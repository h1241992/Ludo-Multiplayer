using System;
using System.Collections.Generic;
using System.Linq;
using Ludo.Contracts.Broadcasts;
using Ludo.Contracts.Shared;

namespace Ludo.Engine;

public record RollEvaluation
{
    public int DiceValue { get; init; }
    public int ConsecutiveSixes { get; init; }
    public bool ThreeSixesPenalty { get; init; }
    public int[] ValidTokenIds { get; init; } = Array.Empty<int>();
    public bool IsAutoMove { get; init; }
    public bool ShouldPassTurn { get; init; }
}

public record MoveResult
{
    public BoardUpdatedDto BoardUpdated { get; init; } = new();
    public bool IsGameOver { get; init; }
    public int WinnerSeatIndex { get; init; } = -1;
    public int NextActiveSeat { get; init; }
}

public static class LudoBoardEngine
{
    public const int MainRingLength = 52;
    public const int HomeStretchStart = 51;
    public const int FinishedStep = 56;
    public const int YardStep = -1;
    public const int HomeEntryStep = 50;

    public static readonly int[] SeatOffsets = { 0, 13, 26, 39 };

    public static readonly HashSet<int> SafeTiles = new()
    {
        0, 8, 13, 21, 26, 34, 39, 47
    };

    /// <summary>
    /// Translates relative step (0-50) to global track index (0-51).
    /// Returns -1 for Yard (-1) or Home Stretch (51-56).
    /// </summary>
    public static int CalculateGlobalIndex(int seatIndex, int relativeStep)
    {
        if (relativeStep >= 0 && relativeStep <= HomeEntryStep)
        {
            return (relativeStep + SeatOffsets[seatIndex]) % MainRingLength;
        }
        return -1;
    }

    /// <summary>
    /// Checks whether a global track index (0-51) is a safe tile.
    /// </summary>
    public static bool IsSafeTile(int globalIndex)
    {
        return globalIndex >= 0 && SafeTiles.Contains(globalIndex);
    }

    /// <summary>
    /// Calculates valid token IDs (subset of [0, 1, 2, 3]) for a given player and dice roll.
    /// </summary>
    public static int[] GetValidTokenIds(int seatIndex, int[] tokenSteps, int diceValue)
    {
        var valid = new List<int>();

        for (int tokenId = 0; tokenId < 4; tokenId++)
        {
            int currentStep = tokenSteps[tokenId];

            if (currentStep == YardStep)
            {
                if (diceValue == 6)
                {
                    valid.Add(tokenId);
                }
            }
            else if (currentStep >= 0 && currentStep <= HomeEntryStep)
            {
                int targetStep = currentStep + diceValue;
                if (targetStep <= FinishedStep)
                {
                    valid.Add(tokenId);
                }
            }
            else if (currentStep >= HomeStretchStart && currentStep < FinishedStep)
            {
                // In home stretch: exact roll or lower is required. Overshoot blocked.
                int stepsRemaining = FinishedStep - currentStep;
                if (diceValue <= stepsRemaining)
                {
                    valid.Add(tokenId);
                }
            }
            // Tokens at FinishedStep (56) cannot move
        }

        return valid.ToArray();
    }

    /// <summary>
    /// Evaluates a dice roll for the active seat, computing consecutive sixes,
    /// three-sixes penalty, valid token IDs, and whether turn should pass immediately.
    /// </summary>
    public static RollEvaluation EvaluateRoll(
        int activeSeat,
        int[] tokenSteps,
        int diceValue,
        int currentConsecutiveSixes)
    {
        if (diceValue == 6)
        {
            int newConsecutiveSixes = currentConsecutiveSixes + 1;
            if (newConsecutiveSixes >= 3)
            {
                return new RollEvaluation
                {
                    DiceValue = diceValue,
                    ConsecutiveSixes = 0, // Reset on penalty
                    ThreeSixesPenalty = true,
                    ValidTokenIds = Array.Empty<int>(),
                    IsAutoMove = false,
                    ShouldPassTurn = true
                };
            }

            var validTokens = GetValidTokenIds(activeSeat, tokenSteps, diceValue);
            return new RollEvaluation
            {
                DiceValue = diceValue,
                ConsecutiveSixes = newConsecutiveSixes,
                ThreeSixesPenalty = false,
                ValidTokenIds = validTokens,
                IsAutoMove = validTokens.Length == 1,
                ShouldPassTurn = validTokens.Length == 0 // 6 with no legal moves forfeits turn
            };
        }
        else
        {
            var validTokens = GetValidTokenIds(activeSeat, tokenSteps, diceValue);
            return new RollEvaluation
            {
                DiceValue = diceValue,
                ConsecutiveSixes = 0, // Non-6 roll resets streak
                ThreeSixesPenalty = false,
                ValidTokenIds = validTokens,
                IsAutoMove = validTokens.Length == 1,
                ShouldPassTurn = validTokens.Length == 0
            };
        }
    }

    /// <summary>
    /// Gets next active seat in clockwise order among the active seats in the room.
    /// In 2-player: [0, 2] -> (0 -> 2 -> 0).
    /// In 4-player: [0, 1, 2, 3] -> (0 -> 1 -> 2 -> 3 -> 0).
    /// </summary>
    public static int GetNextActiveSeat(int currentSeat, IReadOnlyList<int> activeSeats)
    {
        if (activeSeats == null || activeSeats.Count == 0) return currentSeat;

        int currentIndex = -1;
        for (int i = 0; i < activeSeats.Count; i++)
        {
            if (activeSeats[i] == currentSeat)
            {
                currentIndex = i;
                break;
            }
        }

        if (currentIndex == -1) return activeSeats[0];

        int nextIndex = (currentIndex + 1) % activeSeats.Count;
        return activeSeats[nextIndex];
    }

    /// <summary>
    /// Executes a move for the specified token, resolves captures, detects win condition,
    /// evaluates bonus rolls, and determines next active seat.
    /// </summary>
    public static MoveResult ExecuteMove(
        int activeSeat,
        int tokenId,
        int diceValue,
        PlayerStateDto[] players,
        IReadOnlyList<int> activeSeats)
    {
        var activePlayer = players.First(p => p.SeatIndex == activeSeat);
        int fromStep = activePlayer.TokenSteps[tokenId];
        int toStep = (fromStep == YardStep) ? 0 : fromStep + diceValue;

        // Apply new step to moving token
        activePlayer.TokenSteps[tokenId] = toStep;

        int toGlobalIndex = CalculateGlobalIndex(activeSeat, toStep);
        CapturedTokenDto? capturedToken = null;

        // Opponent Capture check on non-safe main ring tiles
        if (toStep >= 0 && toStep <= HomeEntryStep && !IsSafeTile(toGlobalIndex))
        {
            // Clockwise opponent search starting after activeSeat
            var opponentSeats = activeSeats
                .Where(s => s != activeSeat)
                .OrderBy(s => (s - activeSeat + 4) % 4)
                .ToList();

            foreach (int oppSeat in opponentSeats)
            {
                var opponent = players.FirstOrDefault(p => p.SeatIndex == oppSeat);
                if (opponent == null) continue;

                for (int t = 0; t < 4; t++)
                {
                    int oppStep = opponent.TokenSteps[t];
                    if (oppStep >= 0 && oppStep <= HomeEntryStep)
                    {
                        int oppGlobal = CalculateGlobalIndex(oppSeat, oppStep);
                        if (oppGlobal == toGlobalIndex)
                        {
                            // Capture this token and return to yard
                            opponent.TokenSteps[t] = YardStep;
                            capturedToken = new CapturedTokenDto
                            {
                                SeatIndex = oppSeat,
                                TokenId = t,
                                FromGlobalIndex = toGlobalIndex,
                                ToStep = YardStep
                            };
                            break;
                        }
                    }
                }

                if (capturedToken != null)
                {
                    break; // Capture only first matching opponent token
                }
            }
        }

        // Win condition check: all 4 tokens finished at step 56
        bool isGameOver = activePlayer.TokenSteps.All(s => s == FinishedStep);
        int winnerSeat = isGameOver ? activeSeat : -1;

        // Bonus roll check:
        // Roll of 6, capture, or token reaching step 56 (if game not yet won)
        bool earnedBonusRoll = false;
        if (!isGameOver)
        {
            if (diceValue == 6 || capturedToken != null || toStep == FinishedStep)
            {
                earnedBonusRoll = true;
            }
        }

        int nextActiveSeat = isGameOver
            ? activeSeat
            : (earnedBonusRoll ? activeSeat : GetNextActiveSeat(activeSeat, activeSeats));

        var boardUpdated = new BoardUpdatedDto
        {
            SeatIndex = activeSeat,
            TokenId = tokenId,
            FromStep = fromStep,
            ToStep = toStep,
            ToGlobalIndex = toGlobalIndex,
            CapturedToken = capturedToken,
            EarnedBonusRoll = earnedBonusRoll
        };

        return new MoveResult
        {
            BoardUpdated = boardUpdated,
            IsGameOver = isGameOver,
            WinnerSeatIndex = winnerSeat,
            NextActiveSeat = nextActiveSeat
        };
    }
}

