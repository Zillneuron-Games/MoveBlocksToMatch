using UnityEngine;
using System.Collections.Generic;

public class DoubleGame : AGame
{
    public DoubleGame(GameBoardGrid gameBoardGrid, int id, int stepsBest/*, int coinsBest*/, int stepsMinimum, int playedNumber, InscriptionBlock inscriptionBlockRed, InscriptionBlock inscriptionBlockBlue,
                        TargetBlock targetBlockRed, TargetBlock targetBlockBlue, List<MobileBlock> mobileBlock, List<StaticBlock> staticBlocks, Stack<GameplayStep> allMoves)
                         : base(gameBoardGrid, id, stepsBest/*, coinsBest*/, stepsMinimum, playedNumber, inscriptionBlockRed, inscriptionBlockBlue, targetBlockRed, targetBlockBlue, mobileBlock, staticBlocks, allMoves)
    {

    }

    protected override void AddInscriptionBlocks(List<ABlock> blocks)
    {
        blocks.Add(inscriptionBlockRed);
        blocks.Add(inscriptionBlockBlue);
    }

    protected override void AddTargetBlocks(List<ABlock> blocks)
    {
        blocks.Add(targetBlockRed);
        blocks.Add(targetBlockBlue);
    }

    protected override bool AreInscriptionsOnTargets()
    {
        return inscriptionBlockRed.CurrentTile == targetBlockRed.CurrentTile && inscriptionBlockBlue.CurrentTile == targetBlockBlue.CurrentTile;
    }

    protected override void CheckLevelSpecificErrors()
    {
        if (id == 1 && inscriptionBlockRed.CurrentTile.Position.x == inscriptionBlockBlue.CurrentTile.Position.x)
        {
            ThrowErrorEvent(EErrorType.AvailableSteps);
        }
    }

    protected override void StartStoneMatchEffects()
    {
        inscriptionBlockRed.StartStoneMatchEffects();
        inscriptionBlockBlue.StartStoneMatchEffects();
    }

    public override Board GetBoardState()
    {
        int coloredPawnsCount = 2;
        bool hasMobileBlocks = mobileBlocks != null;
        bool hasStaticBlocks = staticBlocks != null;
        int mobileBlocksCount = hasMobileBlocks ? mobileBlocks.Count : 0;
        int staticBlocksCount = hasStaticBlocks ? staticBlocks.Count : 0;

        Piece[] targets = new Piece[coloredPawnsCount];
        targets[0] = new Piece(targetBlockRed.CurrentTile.Position, EPawnColor.Red);
        targets[1] = new Piece(targetBlockBlue.CurrentTile.Position, EPawnColor.Blue);

        Pawn[] pawns = new Pawn[coloredPawnsCount + mobileBlocksCount];
        pawns[0] = new Pawn(inscriptionBlockRed.CurrentTile.Position, EPawnColor.Red);
        pawns[1] = new Pawn(inscriptionBlockBlue.CurrentTile.Position, EPawnColor.Blue);

        if (hasMobileBlocks)
        {
            for (int i = coloredPawnsCount; i < mobileBlocksCount + coloredPawnsCount; i++)
            {
                pawns[i] = new Pawn(mobileBlocks[i - coloredPawnsCount].CurrentTile.Position, EPawnColor.Grey);
            }
        }

        Block[] blocks = new Block[staticBlocksCount];

        if (hasStaticBlocks)
        {
            for (int i = 0; i < staticBlocksCount; i++)
            {
                blocks[i] = new Block(staticBlocks[i].CurrentTile.Position);
            }
        }

        return new Board(gameBoardGrid.Width, gameBoardGrid.Height, pawns, blocks, targets);
    }
}
