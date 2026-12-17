using ChessEngine;
using System.Numerics;

namespace ChessAPi
{
    public static class GeneralGameplayManager
    {
        public static async Task<(bool madeMove, Move? move, Board newBoard, double score)> EngineMove(
            bool white,
            Board board,
            int depth,
            int thinkTime)
        {
            return await Task.Run(() =>
            {
                var (move, score) = Calculate.Board(white, board, depth, thinkTime);

                Board newBoard = default;

                if (move != null)
                {
                    newBoard = board.MovePiece(move ?? new Move());
                }

                if (double.IsInfinity(score))
                    score = 0;

                return (move != null, move, newBoard, score);
            });
        }

        public static List<Move> GetLegalMoves(bool white, Board board)
        {
            var moves = Calculate.GetAllMoves(white, in board);

            moves.RemoveAll(move => Calculate.IsSquareAttacked(white, board.MovePiece(move),
                BitOperations.TrailingZeroCount(
                    white ? board.whiteKing : board.blackKing
                    )
                ));

            


            return moves;
        }

        //public static bool MoveWasCastle(bool white, Board board, Move move)
        //{
        //    var (allowed, _short, _long) = Calculate.CanCastle(white, board);

        //    if (allowed)
        //    {
        //        if (_short)
        //        {
        //            if (move == (white ? Calculate.whiteShortCastleKing : Calculate.blackShortCastleKing))
        //            {
        //                Calculate.ApplyCastle(white, board, true);
        //                return true;
        //            }
        //        }
        //        else if (_long)
        //        {
        //            if (move == (white ? Calculate.whiteLongCastleKing : Calculate.blackLongCastleKing))
        //            {
        //                Calculate.ApplyCastle(white, board, false);
        //                return true;
        //            }
        //        }
        //    }

        //    return false;
        //}
    }
}
