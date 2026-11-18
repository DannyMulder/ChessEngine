using System.Numerics;

namespace ChessEngine
{
    public static class Evaluate
    {
        public static double Board(bool white, Board board)
        {
            double score = 0;

            // White
            score += BitOperations.PopCount(board.whitePawns) * 1;
            score += BitOperations.PopCount(board.whiteKnights) * 3;
            score += BitOperations.PopCount(board.whiteBishops) * 3;
            score += BitOperations.PopCount(board.whiteRooks) * 5;
            score += BitOperations.PopCount(board.whiteQueen) * 9;

            // Black
            score -= BitOperations.PopCount(board.blackPawns) * 1;
            score -= BitOperations.PopCount(board.blackKnights) * 3;
            score -= BitOperations.PopCount(board.blackBishops) * 3;
            score -= BitOperations.PopCount(board.blackRooks) * 5;
            score -= BitOperations.PopCount(board.blackQueen) * 9;

            return white ? score : -score;
        }
    }
}
