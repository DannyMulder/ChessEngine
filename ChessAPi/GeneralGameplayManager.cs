using ChessEngine;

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
            var moves = Calculate.GetAllMoves(white, board);

            moves.RemoveAll(move => Calculate.IsSquareAttacked(white, board.MovePiece(move)));

            return moves;
        }
    }
}
