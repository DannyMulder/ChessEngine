using System.Numerics;
using static System.Formats.Asn1.AsnWriter;

namespace ChessEngine
{
    public static class Evaluate
    {
        private static readonly double[] whiteKingTable = [
            -2, -2, -2, -2, -2, -2, -2, -2,
            -2, -2, -2, -2, -2, -2, -2, -2,
            -2, -2, -2, -2, -2, -2, -2, -2,
            -2, -2, -2, -2, -2, -2, -2, -2,
            -2, -2, -2, -2, -2, -2, -2, -2,
            -1, -1, -1, -1, -1, -1, -1, -1,
            -0.1, -0.1, -0.1, -0.1, -0.1, -0.1, -0.1, -0.1,
            0.75, 1, 1, 0, 0, 0, 1, 0.75
        ];

        private static readonly double[] blackKingTable = [
            0.75, 1, 1, 0, 0, 0, 1, 0.75
            -0.1, -0.1, -0.1, -0.1, -0.1, -0.1, -0.1, -0.1,
            -1, -1, -1, -1, -1, -1, -1, -1,
            -2, -2, -2, -2, -2, -2, -2, -2,
            -2, -2, -2, -2, -2, -2, -2, -2,
            -2, -2, -2, -2, -2, -2, -2, -2,
            -2, -2, -2, -2, -2, -2, -2, -2,
            -2, -2, -2, -2, -2, -2, -2, -2,
        ];

        private static readonly double[] knightCenter = [
            -1, -0.5, -0.5, -0.5, -0.5, -0.5, -0.5, -1,
            -0.5, -0.05, 0.125, 0.125, 0.125, 0.125, -0.05, -0.5,
            -0.5, -0.05, 0.25, 0.25, 0.25, 0.25, -0.05, -0.5,
            -0.5, -0.05, 0.25, 0.5, 0.5, 0.25, -0.05, -0.5,
            -0.5, -0.05, 0.25, 0.5, 0.5, 0.25, -0.05, -0.5,
            -0.5, -0.05, 0.25, 0.25, 0.25, 0.25, -0.05, -0.5,
            -0.5, -0.05, 0.125, 0.125, 0.125, 0.125, -0.05, -0.5,
            -1, -0.5, -0.5, -0.5, -0.5, -0.5, -0.5, -1,
        ];

        private static readonly double[] centerTable = [
            -1, -1, -1, -1, -1, -1, -1, -1,
            -1, -0.5, -0.25, 0, 0, -0.25, -0.5, -1,
            -1, -1, 0.25, 0.25, 0.25, 0.25, -1, -1,
            -1, -1, 0.25, 0.5, 0.5, 0.25, -1, -1,
            -1, -1, 0.25, 0.5, 0.5, 0.25, -1, -1,
            -1, -1, 0.25, 0.25, 0.25, 0.25, -1, -1,
            -1, -0.5, -0.25, 0, 0, -0.25, -0.5, -1,
            -1, -1, -1, -1, -1, -1, -1, -1,
        ];

        private static readonly int[] whiteOrdering = [
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 1, 2, 2, 1, 0, 0,
            0, 1, 2, 3, 3, 2, 1, 0,
            2, 3, 4, 5, 5, 4, 3, 2, 
            1, 5, 5, 5, 5, 5, 5, 1
        ];

        private static readonly int[] blackOrdering = [
            1, 5, 5, 5, 5, 5, 5, 1,
            2, 3, 4, 5, 5, 4, 3, 2,
            0, 1, 2, 3, 3, 2, 1, 0,
            0, 0, 1, 2, 2, 1, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0
        ];

        public static double Move(bool white, in Move move, Board board)
        {
            int[] ordering = white ? whiteOrdering : blackOrdering;

            return ordering[move.end] - ordering[move.start];
        }

        public static double Board(bool white, Board board)
        {
            double score = 0;

            score += MaterialCount(in board);
            score += Center(in board);
            score += KnightCenter(in board);
            score += KingSafety(white, in board);

            return white ? score : -score;
        }

        private static int MaterialCount(in Board board)
        {
            int score = 0;

            score += BitOperations.PopCount(board.whitePawns) * 1;
            score += BitOperations.PopCount(board.whiteKnights) * 3;
            score += BitOperations.PopCount(board.whiteBishops) * 3;
            score += BitOperations.PopCount(board.whiteRooks) * 5;
            score += BitOperations.PopCount(board.whiteQueens) * 9;

            score -= BitOperations.PopCount(board.blackPawns) * 1;
            score -= BitOperations.PopCount(board.blackKnights) * 3;
            score -= BitOperations.PopCount(board.blackBishops) * 3;
            score -= BitOperations.PopCount(board.blackRooks) * 5;
            score -= BitOperations.PopCount(board.blackQueens) * 9;

            return score;
        }

        private static double Center(in Board board)
        {
            double score = 0;

            ulong[] whitePieces = [
                board.whitePawns, board.whiteKnights, board.whiteBishops,
                board.whiteRooks, board.whiteQueens, board.whiteKing
            ];

            ulong[] blackPieces = [
                board.blackPawns, board.blackKnights, board.blackBishops,
                board.blackRooks, board.blackQueens, board.blackKing
            ];

            foreach (ulong pieces in whitePieces)
            {
                ulong _pieces = pieces;

                while (_pieces != 0)
                {
                    int index = BitOperations.TrailingZeroCount(_pieces);
                    score += centerTable[index];
                    _pieces &= _pieces - 1;
                }
            }

            foreach (ulong pieces in blackPieces)
            {
                ulong _pieces = pieces;

                while (_pieces != 0)
                {
                    int index = BitOperations.TrailingZeroCount(_pieces);
                    score -= centerTable[index];
                    _pieces &= _pieces - 1;
                }
            }

            return score;
        }

        private static double KnightCenter(in Board board)
        {
            double score = 0;

            ulong[] allPieces = [board.whiteKnights, board.blackKnights];
            foreach (ulong pieces in allPieces)
            {
                ulong _pieces = pieces;

                while (_pieces != 0)
                {
                    score += knightCenter[BitOperations.TrailingZeroCount(_pieces)];
                    _pieces &= _pieces - 1;
                }
            }

            return score;
        }

        private static double KingSafety(bool white, in Board board)
        {
            double score = 0;

            int kingPos = BitOperations.TrailingZeroCount(
                white ? board.whiteKing : board.blackKing
            );

            score += white ? whiteKingTable[kingPos] : blackKingTable[kingPos];

            return score;
        }
    }
}
