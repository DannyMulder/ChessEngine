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

                Board newBoard = board;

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
            var moves = Calculate.GetAllMoves(white, board);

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
                if (_long)
                {
                    Move king = white ? Calculate.whiteLongCastleKing : Calculate.blackLongCastleKing;
                    Move rook = white ? Calculate.whiteLongCastleRook : Calculate.blackLongCastleRook;

                    moves.Add(king);
                    moves.Add(rook);
                }
            }

            return moves;
        }

        public static (bool was, Board board) MoveWasCastle(bool white, Board board, in Move move)
        {
            var (allowed, _short, _long) = Calculate.CanCastle(white, in board);

            if (allowed)
            {
                if (_short)
                {
                    if (move == (white ? Calculate.whiteShortCastleKing : Calculate.blackShortCastleKing))
                    {
                        return (true, Calculate.ApplyCastle(white, ref board, true));
                    }
                }
                else if (_long)
                {
                    if (move == (white ? Calculate.whiteLongCastleKing : Calculate.blackLongCastleKing))
                    {
                        return (true, Calculate.ApplyCastle(white, ref board, false));
                    }
                }
            }

            return (false, board);
        }

        public static (bool was, Board board) MoveWasPromotion(bool white, Board board, in Move move, int type)
        {
            bool allowed = Calculate.CanPromote(white, move, type);

            if (allowed)
            {
                return (true, Calculate.ApplyPromotion(white, ref board, in move, type));
            }

            return (false, board);
        }
    }
}
