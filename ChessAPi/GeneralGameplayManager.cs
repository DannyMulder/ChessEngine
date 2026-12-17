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

            var (allowed, _short, _long) = Calculate.CanCastle(white, in board);

            if (allowed)
            {
                if (_short)
                {
                    Move king = white ? Calculate.whiteShortCastleKing : Calculate.blackShortCastleKing;
                    Move rook = white ? Calculate.whiteShortCastleRook : Calculate.blackShortCastleRook;

                    moves.Add(king);
                    moves.Add(rook);
                }
                else if (_long)
                {
                    Move king = white ? Calculate.whiteLongCastleKing : Calculate.blackLongCastleKing;
                    Move rook = white ? Calculate.whiteLongCastleRook : Calculate.blackLongCastleRook;

                    moves.Add(king);
                    moves.Add(rook);
                }
            }

            return moves;
        }

        public static (bool was, Board board) MoveWasCastle(bool white, Board board, Move move)
        {
            var (allowed, _short, _long) = Calculate.CanCastle(white, board);

            if (allowed)
            {
                if (_short)
                {
                    if (move == (white ? Calculate.whiteShortCastleKing : Calculate.blackShortCastleKing))
                    {
                        return (true, Calculate.ApplyCastle(white, board, true));
                    }
                }
                else if (_long)
                {
                    if (move == (white ? Calculate.whiteLongCastleKing : Calculate.blackLongCastleKing))
                    {
                        return (true, Calculate.ApplyCastle(white, board, false));
                    }
                }
            }

            return (false, board);
        }
    }
}
