using System.Diagnostics;
using System.Numerics;

namespace ChessEngine
{
    public class Calculate
    {
        public static int nodes = 0;
        public static (Move? move, double score) Board(bool white, Board board, int depth = 1, int thinkTimeInSeconds = 3)
        {
            Move? bestMove = null;
            double bestScore = 0;
            Stopwatch sw = Stopwatch.StartNew();

            for (int currentDepth = 1; currentDepth < depth + 1; currentDepth++)
            {
                if (sw.ElapsedMilliseconds >= thinkTimeInSeconds * 1000) break;
                (bestMove, bestScore) = Run(white, in board, currentDepth);
                //Console.WriteLine("Depth: " + currentDepth);
                //Console.WriteLine("Time: " + sw.ElapsedMilliseconds);
                //Console.WriteLine("Nodes: " + nodes);
                //Console.WriteLine($"${(white ? "White" : "Black")}: " + Program.MoveToString(bestMove ?? new Move(0, 0, 0)));
                //Console.WriteLine("");
            }

            sw.Stop();

            return (bestMove, bestScore);
        }

        private static (Move?, double) Run(bool white, in Board board, int depth = 1)
        {
            double bestScore = double.NegativeInfinity;
            Move? bestMove = null;

            List<Move> moves = GetAllMoves(white, board);

            if (moves.Count == 0)
            {
                if (IsSquareAttacked(white, board))
                    Console.WriteLine("Checkmated by: " + white);
                else Console.WriteLine("Stalemated by: " + white);

                return (bestMove, bestScore);
            }

            foreach (Move move in moves)
            {
                Board newBoard = board.MovePiece(move);

                nodes++;

                double score = -Search(
                    !white,
                    in newBoard,
                    depth - 1,
                    double.NegativeInfinity,
                    double.PositiveInfinity
                );

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                }
            }

            return (bestMove, bestScore);
        }

        static double Search(bool white, in Board board, int depth, double alpha, double beta)
        {
            if (board.whiteKing == 0)
                return white ? -100000 : 100000;

            if (board.blackKing == 0)
                return white ? 100000 : -100000;

            if (depth == 0)
                return Evaluate.Board(white, board);

            List<Move> moves = GetAllMoves(white, board);

            if (moves.Count == 0)
            {
                if (IsSquareAttacked(white, board))
                    return -100000 - depth; // CHECKMATE

                return 0; // STALEMATE
            }

            foreach (Move move in moves)
            {
                Board newBoard = board.MovePiece(move);

                if (IsSquareAttacked(white, in newBoard))
                    continue;

                nodes++;

                double score = -Search(
                    !white,
                    in newBoard,
                    depth - 1,
                    -beta,
                    -alpha
                );

                if (score >= beta)
                    return beta;

                alpha = Math.Max(alpha, score);
            }

            return alpha;
        }

        public static List<Move> GetAllMoves(bool white, in Board board)
        {
            List<Move> moves = [];
            ulong ownPieces = board.Occupying(white);
            ulong enemyPieces = board.Occupying(!white);

            ulong[] pieces = [
                white ? board.whitePawns : board.blackPawns,
                white ? board.whiteKnights : board.blackKnights,
                white ? board.whiteBishops : board.blackBishops,
                white ? board.whiteRooks : board.blackRooks,
                white ? board.whiteQueens : board.blackQueens,
                white ? board.whiteKing : board.blackKing
                ];

            int[][][][] searches = [
                white ? Moves.WhitePawnMoves : Moves.BlackPawnMoves,
                Moves.KnightMoves,
                Moves.BishopMoves,
                Moves.RookMoves,
                Moves.QueenMoves,
                Moves.KingMoves
            ];

            for (int i = 0; i < 6; i++)
            {
                ulong piece = pieces[i];
                int[][][] search = searches[i];

                while (piece != 0)
                {
                    int index = BitOperations.TrailingZeroCount(piece);
                    if (i == 0)
                    {
                        foreach (int[] direction in search[index])
                        {
                            foreach (int position in direction)
                            {
                                ulong mask = 1UL << position;

                                if ((enemyPieces & mask) != 0 || (ownPieces & mask) != 0)
                                    break;

                                moves.Add(new Move(index, position, white ? (byte)0 : (byte)6));
                            }
                        }
                        int[] attacks = white
                            ? Moves.WhitePawnAttacks[index][0]
                            : Moves.BlackPawnAttacks[index][0];

                        foreach (int position in attacks)
                        {
                            ulong mask = 1UL << position;

                            if ((enemyPieces & mask) != 0)
                                moves.Add(new Move(index, position, white ? (byte)0 : (byte)6));
                        }
                    }
                    else
                    {
                        foreach (int[] direction in search[index])
                        {
                            foreach (int position in direction)
                            {
                                ulong mask = 1UL << position;

                                if ((ownPieces & mask) != 0)
                                    break;

                                moves.Add(new Move(index, position, white ? (byte)i : (byte)(6 + i)));

                                if ((enemyPieces & mask) != 0)
                                    break;
                            }
                        }
                    }
                    piece &= piece - 1;
                }
            }

            for (int i = moves.Count - 1; i >= 0; i--)
                if (IsSquareAttacked(white, board.MovePiece(moves[i])))
                    moves.RemoveAt(i);

            SortMoves(white, in moves, board);

            return moves;
        }

        public static void SortMoves(bool white, in List<Move> moves, Board board)
        {
            moves.Sort((a, b) =>
                Evaluate.Move(white, in b, board).CompareTo(Evaluate.Move(white, in a, board))
            );
        }

        public static bool IsSquareAttacked(bool white, in Board board)
        {
            ulong ownPieces = board.Occupying(white);
            ulong enemyPieces = board.Occupying(!white);

            int kingPos = BitOperations.TrailingZeroCount(
                white ? board.whiteKing : board.blackKing
            );

            ulong pawns = white ? board.blackPawns : board.whitePawns;
            ulong knights = white ? board.blackKnights : board.whiteKnights;
            ulong bishops = white ? board.blackBishops : board.whiteBishops;
            ulong rooks = white ? board.blackRooks : board.whiteRooks;
            ulong queens = white ? board.blackQueens : board.whiteQueens;
            ulong king = white ? board.blackKing : board.whiteKing;

            try
            {
                foreach (int[] direction in Moves.RookMoves[kingPos])
                    foreach (int position in direction)
                    {
                        ulong mask = 1UL << position;
                        if ((ownPieces & mask) != 0) break;

                        if ((enemyPieces & mask) != 0)
                        {
                            if ((rooks & mask) != 0 || (queens & mask) != 0)
                                return true;

                            break;
                        }
                    }

                foreach (int[] direction in Moves.BishopMoves[kingPos])
                    foreach (int position in direction)
                    {
                        ulong mask = 1UL << position;
                        if ((ownPieces & mask) != 0) break;

                        if ((enemyPieces & mask) != 0)
                        {
                            if ((bishops & mask) != 0 || (queens & mask) != 0)
                                return true;

                            break;
                        }
                    }

                foreach (int[] direction in Moves.KnightMoves[kingPos])
                    if ((knights & 1UL << direction[0]) != 0) return true;

                foreach (int[] direction in Moves.KingMoves[kingPos])
                    if ((king & 1UL << direction[0]) != 0) return true;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                Console.WriteLine($"White: {white}");
                Console.WriteLine($"White king: {board.whiteKing:X16}");
                Console.WriteLine($"Black king: {board.blackKing:X16}");
                Console.WriteLine(kingPos);
            }

            return false;
        }

        private static ulong whiteShortCastle = 0x0000000000000006;
        private static ulong whiteLongCastle = 0x0000000000000006;
        private static ulong blackShortCastle = 0x0000000000000006;
        private static ulong blackLongCastle = 0x0000000000000006;

        //public static (bool allowed, bool _short, bool _long) CanCastle(bool white, Board board)
        //{

        //}
    }
}
