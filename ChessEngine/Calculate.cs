using System.Numerics;

namespace ChessEngine
{
    internal class Calculate
    {
        public static (int start, int end) Board(bool white, Board board, int depth, int thinkTimeInSeconds)
        {

            (int start, int end) move = (0, 0);

            while (board.whitePawns != 0)
            {
                int startPos = BitOperations.TrailingZeroCount(board.whitePawns);

                CalcPawns(startPos);

                board.whitePawns &= board.whitePawns - 1;
            }

            return move;
        }

        private static ulong[] CalcPawns(int start)
        {
            ulong end = Moves.WhitePawnMovesMove[start];

            while (end != 0)
            {
                int endPos = BitOperations.TrailingZeroCount(end);



                end &= end - 1;
            }

            return [];
        }
    }
}
