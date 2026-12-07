using System.Linq;
using Ludo.Contracts.Shared;
using Ludo.Engine;
using Xunit;

namespace Ludo_Server.Tests;

public class LudoBoardEngineTests
{
    private static PlayerStateDto CreatePlayer(int seatIndex, int[]? tokenSteps = null)
    {
        return new PlayerStateDto
        {
            PlayerId = $"p_{seatIndex}",
            SeatIndex = seatIndex,
            DisplayName = $"Player_{seatIndex}",
            IsConnected = true,
            TokenSteps = tokenSteps ?? [-1, -1, -1, -1]
        };
    }

    [Fact]
    public void Test01_YardExitTest()
    {
        // 1. Yard Exit Test: Token at -1 with rolls 1..5 returns validTokenIds = [];
        //    roll of 6 returns [0, 1, 2, 3] and moves selected token to RelativeStep = 0.
        int seatIndex = 0;
        int[] tokenSteps = [-1, -1, -1, -1];

        for (int dice = 1; dice <= 5; dice++)
        {
            var valid = LudoBoardEngine.GetValidTokenIds(seatIndex, tokenSteps, dice);
            Assert.Empty(valid);
        }

        var validOnSix = LudoBoardEngine.GetValidTokenIds(seatIndex, tokenSteps, 6);
        Assert.Equal([0, 1, 2, 3], validOnSix);

        var players = new[] { CreatePlayer(0, tokenSteps) };
        var moveResult = LudoBoardEngine.ExecuteMove(0, 0, 6, players, [0, 2]);

        Assert.Equal(0, moveResult.BoardUpdated.ToStep);
        Assert.Equal(0, moveResult.BoardUpdated.ToGlobalIndex);
        Assert.Equal(0, players[0].TokenSteps[0]);
        Assert.True(moveResult.BoardUpdated.EarnedBonusRoll);
    }

    [Fact]
    public void Test02_GlobalIndexWrapAroundTest()
    {
        // 2. Global Index Wrap-Around Test: Seat 3 (Blue, offset 39) moving from
        //    RelativeStep = 12 (GlobalIndex = 51) by 1 step lands on RelativeStep = 13 (GlobalIndex = 0, Red's spawn tile).
        int seat3 = 3;
        int stepBefore = 12;
        int globalBefore = LudoBoardEngine.CalculateGlobalIndex(seat3, stepBefore);
        Assert.Equal(51, globalBefore);

        var players = new[]
        {
            CreatePlayer(0),
            CreatePlayer(1),
            CreatePlayer(2),
            CreatePlayer(3, [stepBefore, -1, -1, -1])
        };

        var moveResult = LudoBoardEngine.ExecuteMove(seat3, 0, 1, players, [0, 1, 2, 3]);

        Assert.Equal(13, moveResult.BoardUpdated.ToStep);
        Assert.Equal(0, moveResult.BoardUpdated.ToGlobalIndex);
        Assert.Equal(13, players[3].TokenSteps[0]);
    }

    [Fact]
    public void Test03_HomeColumnEntryTest()
    {
        // 3. Home Column Entry Test: Seat 0..3 moving from RelativeStep = 50
        //    by 1 step enters RelativeStep = 51 (toGlobalIndex = -1), bypassing GlobalIndex = SeatOffset.
        for (int seat = 0; seat < 4; seat++)
        {
            int globalAt50 = LudoBoardEngine.CalculateGlobalIndex(seat, 50);
            int expectedGlobal = (50 + LudoBoardEngine.SeatOffsets[seat]) % 52;
            Assert.Equal(expectedGlobal, globalAt50);

            var players = new[] { CreatePlayer(seat, [50, -1, -1, -1]) };
            var moveResult = LudoBoardEngine.ExecuteMove(seat, 0, 1, players, [0, 1, 2, 3]);

            Assert.Equal(51, moveResult.BoardUpdated.ToStep);
            Assert.Equal(-1, moveResult.BoardUpdated.ToGlobalIndex);
            Assert.Equal(51, players[0].TokenSteps[0]);
        }
    }

    [Fact]
    public void Test04_ExactRollTo56Test()
    {
        // 4. Exact Roll to 56 Test: Token at RelativeStep = 53 with roll 3 is valid (toStep = 56);
        //    with roll 4, 5, 6 is excluded from validTokenIds.
        int seat = 0;
        int[] steps = [53, 56, 56, 56];

        var validWith3 = LudoBoardEngine.GetValidTokenIds(seat, steps, 3);
        Assert.Contains(0, validWith3);

        var validWith4 = LudoBoardEngine.GetValidTokenIds(seat, steps, 4);
        Assert.DoesNotContain(0, validWith4);

        var validWith5 = LudoBoardEngine.GetValidTokenIds(seat, steps, 5);
        Assert.DoesNotContain(0, validWith5);

        var validWith6 = LudoBoardEngine.GetValidTokenIds(seat, steps, 6);
        Assert.DoesNotContain(0, validWith6);
    }

    [Fact]
    public void Test05_ThreeConsecutiveSixesTest()
    {
        // 5. Three Consecutive Sixes Test: Rolling 6, moving, rolling 6, moving,
        //    and rolling 6 a third time sets threeSixesPenalty = true, clears validTokenIds,
        //    and switches activeSeatIndex.
        int seat = 0;
        int[] steps = [0, 5, 10, 15];

        // 1st roll of 6
        var roll1 = LudoBoardEngine.EvaluateRoll(seat, steps, 6, currentConsecutiveSixes: 0);
        Assert.Equal(1, roll1.ConsecutiveSixes);
        Assert.False(roll1.ThreeSixesPenalty);
        Assert.False(roll1.ShouldPassTurn);

        // 2nd roll of 6
        var roll2 = LudoBoardEngine.EvaluateRoll(seat, steps, 6, currentConsecutiveSixes: 1);
        Assert.Equal(2, roll2.ConsecutiveSixes);
        Assert.False(roll2.ThreeSixesPenalty);
        Assert.False(roll2.ShouldPassTurn);

        // 3rd roll of 6
        var roll3 = LudoBoardEngine.EvaluateRoll(seat, steps, 6, currentConsecutiveSixes: 2);
        Assert.Equal(0, roll3.ConsecutiveSixes); // Reset
        Assert.True(roll3.ThreeSixesPenalty);
        Assert.Empty(roll3.ValidTokenIds);
        Assert.True(roll3.ShouldPassTurn);

        int nextSeat = LudoBoardEngine.GetNextActiveSeat(seat, [0, 1, 2, 3]);
        Assert.Equal(1, nextSeat);
    }

    [Fact]
    public void Test06_SafeTileImmunityTest()
    {
        // 6. Safe Tile Immunity Test: Seat 1 (Green, offset 13) at RelativeStep = 0 (GlobalIndex = 13)
        //    is landed on by Seat 0 (Red, offset 0) at RelativeStep = 13 (GlobalIndex = 13).
        //    Verify capturedToken == null because 13 is in the Safe Tile set.
        var players = new[]
        {
            CreatePlayer(0, [12, -1, -1, -1]), // Will move 12 + 1 = 13
            CreatePlayer(1, [0, -1, -1, -1])   // At step 0 (GlobalIndex 13)
        };

        var moveResult = LudoBoardEngine.ExecuteMove(0, 0, 1, players, [0, 1]);

        Assert.Equal(13, moveResult.BoardUpdated.ToStep);
        Assert.Equal(13, moveResult.BoardUpdated.ToGlobalIndex);
        Assert.Null(moveResult.BoardUpdated.CapturedToken);
        Assert.Equal(0, players[1].TokenSteps[0]); // Green remains at 0, not returned to yard
    }

    [Fact]
    public void Test07_NonSafeCaptureAndBonusTurnTest()
    {
        // 7. Non-Safe Capture & Bonus Turn Test: Seat 0 at RelativeStep = 14 (GlobalIndex = 14)
        //    lands on Seat 1 at RelativeStep = 1 (GlobalIndex = 14).
        //    Verify Seat 1's token resets to -1, capturedToken is populated,
        //    earnedBonusRoll == true, and activeSeatIndex remains 0.
        var players = new[]
        {
            CreatePlayer(0, [10, -1, -1, -1]), // Will move 10 + 4 = 14
            CreatePlayer(1, [1, -1, -1, -1])   // At step 1 (GlobalIndex 1 + 13 = 14)
        };

        var moveResult = LudoBoardEngine.ExecuteMove(0, 0, 4, players, [0, 1]);

        Assert.Equal(14, moveResult.BoardUpdated.ToStep);
        Assert.Equal(14, moveResult.BoardUpdated.ToGlobalIndex);
        Assert.NotNull(moveResult.BoardUpdated.CapturedToken);
        Assert.Equal(1, moveResult.BoardUpdated.CapturedToken.SeatIndex);
        Assert.Equal(0, moveResult.BoardUpdated.CapturedToken.TokenId);
        Assert.Equal(-1, moveResult.BoardUpdated.CapturedToken.ToStep);
        Assert.Equal(-1, players[1].TokenSteps[0]); // Returned to yard
        Assert.True(moveResult.BoardUpdated.EarnedBonusRoll);
        Assert.Equal(0, moveResult.NextActiveSeat); // Remains seat 0
    }

    [Fact]
    public void Test08_SixPlusCaptureResetTest()
    {
        // 8. 6 + Capture Reset Test: Player rolls 6 (consecutiveSixes = 1), moves token,
        //    then rolls 4 and captures an opponent.
        //    Verify consecutiveSixes resets to 0 while earnedBonusRoll is true.
        var players = new[]
        {
            CreatePlayer(0, [10, -1, -1, -1]),
            CreatePlayer(1, [1, -1, -1, -1])
        };

        // Player rolled 6 earlier -> consecutiveSixes was 1.
        // Now rolls 4:
        var rollEval = LudoBoardEngine.EvaluateRoll(0, players[0].TokenSteps, 4, currentConsecutiveSixes: 1);
        Assert.Equal(0, rollEval.ConsecutiveSixes); // Non-6 resets streak to 0

        // Execute move with 4 that captures opponent:
        var moveResult = LudoBoardEngine.ExecuteMove(0, 0, 4, players, [0, 1]);

        Assert.NotNull(moveResult.BoardUpdated.CapturedToken);
        Assert.True(moveResult.BoardUpdated.EarnedBonusRoll);
        Assert.Equal(0, moveResult.NextActiveSeat);
    }

    [Fact]
    public void Test09_SixWithNoLegalMovesTest()
    {
        // 9. 6 With No Legal Moves Test: Player has 3 tokens at 56 and 1 token at 54.
        //    Player rolls 6. Verify validTokenIds is empty (54 + 6 exceeds 56)
        //    and turn advances to the next player despite rolling a 6.
        int seat = 0;
        int[] steps = [56, 56, 56, 54];

        var rollEval = LudoBoardEngine.EvaluateRoll(seat, steps, 6, currentConsecutiveSixes: 0);

        Assert.Empty(rollEval.ValidTokenIds);
        Assert.True(rollEval.ShouldPassTurn);

        int nextSeat = LudoBoardEngine.GetNextActiveSeat(seat, [0, 2]);
        Assert.Equal(2, nextSeat); // In 2-player mode, passes from 0 to 2
    }

    [Fact]
    public void Test10_WinConditionTest()
    {
        // 10. Win Condition Test: Player has 3 tokens at 56 and 1 token at 54, rolls 2,
        //     and moves the final token to 56. Verify room state transitions to GameOver
        //     and emits MatchEndedDto (reason = "AllTokensHome").
        var players = new[]
        {
            CreatePlayer(0, [56, 56, 56, 54]),
            CreatePlayer(2, [0, 0, 0, 0])
        };

        var valid = LudoBoardEngine.GetValidTokenIds(0, players[0].TokenSteps, 2);
        Assert.Equal([3], valid);

        var moveResult = LudoBoardEngine.ExecuteMove(0, 3, 2, players, [0, 2]);

        Assert.Equal(56, moveResult.BoardUpdated.ToStep);
        Assert.True(moveResult.IsGameOver);
        Assert.Equal(0, moveResult.WinnerSeatIndex);
        Assert.False(moveResult.BoardUpdated.EarnedBonusRoll); // Game is over, no further bonus turn
    }

    [Fact]
    public void Test11_TurnOrderProgression_TwoPlayerVsFourPlayer()
    {
        // 2-Player mode: seats [0, 2]
        int[] twoPlayerSeats = [0, 2];
        Assert.Equal(2, LudoBoardEngine.GetNextActiveSeat(0, twoPlayerSeats));
        Assert.Equal(0, LudoBoardEngine.GetNextActiveSeat(2, twoPlayerSeats));

        // 4-Player mode: seats [0, 1, 2, 3]
        int[] fourPlayerSeats = [0, 1, 2, 3];
        Assert.Equal(1, LudoBoardEngine.GetNextActiveSeat(0, fourPlayerSeats));
        Assert.Equal(2, LudoBoardEngine.GetNextActiveSeat(1, fourPlayerSeats));
        Assert.Equal(3, LudoBoardEngine.GetNextActiveSeat(2, fourPlayerSeats));
        Assert.Equal(0, LudoBoardEngine.GetNextActiveSeat(3, fourPlayerSeats));
    }
}

