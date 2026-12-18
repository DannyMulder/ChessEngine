using System.Diagnostics;
using System.Numerics;

// Radnom comment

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
                return (bestMove, bestScore);

            foreach (Move move in moves)
            {
                nodes++;

                double score = -Search(
                    !white,
                    board.MovePiece(move),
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

        static double Search(bool white, Board board, int depth, double alpha, double beta)
        {
            if (depth == 0)
                return Evaluate.Board(white, board);

            List<Move> moves = GetAllMoves(white, board);

            if (moves.Count == 0)
            {
                if (IsSquareAttacked(white, board,
                    BitOperations.TrailingZeroCount(
                        white ? board.whiteKing : board.blackKing
                        )
                    ))
                    return -100000 - depth; // CHECKMATE

                return 0; // STALEMATE
            }

            foreach (Move move in moves)
            {
                nodes++;

                double score = -Search(
                    !white,
                    board.MovePiece(move),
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

        public static List<Move> GetAllMoves(bool white, Board board)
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

            moves.RemoveAll(move =>
            {
                Board newBoard = board.MovePiece(move);
                if (IsSquareAttacked(white, newBoard,
                    BitOperations.TrailingZeroCount(
                        white ? newBoard.whiteKing : newBoard.blackKing
                        )
                    )) return true;

                return false;
            });

            // Should be Engine Side
            SortMoves(white, in moves, board);

            return moves;
        }

        public static void SortMoves(bool white, in List<Move> moves, Board board)
        {
            moves.Sort((a, b) =>
                Evaluate.Move(white, in b, board).CompareTo(Evaluate.Move(white, in a, board))
            );
        }

        public static bool IsSquareAttacked(bool white, in Board board, int square)
        {
            ulong ownPieces = board.Occupying(white);
            ulong enemyPieces = board.Occupying(!white);

            ulong pawns = white ? board.blackPawns : board.whitePawns;
            ulong knights = white ? board.blackKnights : board.whiteKnights;
            ulong bishops = white ? board.blackBishops : board.whiteBishops;
            ulong rooks = white ? board.blackRooks : board.whiteRooks;
            ulong queens = white ? board.blackQueens : board.whiteQueens;
            ulong king = white ? board.blackKing : board.whiteKing;

            try
            {
                foreach (int[] direction in Moves.RookMoves[square])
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

                foreach (int[] direction in Moves.BishopMoves[square])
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

                foreach (int[] direction in Moves.KnightMoves[square])
                    if ((knights & 1UL << direction[0]) != 0) return true;

                foreach (int[] direction in Moves.KingMoves[square])
                    if ((king & 1UL << direction[0]) != 0) return true;

                foreach (int position in white ? Moves.WhitePawnAttacks[square][0] : Moves.BlackPawnAttacks[square][0])
                    if ((pawns & 1UL << position) != 0) return true;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }

            return false;
        }

        // Castling
        private static readonly ulong whiteShortCastleSquares = 0x6000000000000000;
        private static readonly ulong whiteLongCastlePieces = 0x0E00000000000000;
        private static readonly ulong whiteLongCastleAttacking = 0x0C00000000000000;
        private static readonly ulong blackShortCastleSquares = 0x0000000000000060;
        private static readonly ulong blackLongCastlePieces = 0x000000000000000E;
        private static readonly ulong blackLongCastleAttacking = 0x000000000000000C;

        // Can still castle even if king is moved or rooks
        public static (bool allowed, bool _short, bool _long) CanCastle(bool white, in Board board)
        {
            if (white ? board.whiteCastled : board.blackCastled) return (false, false, false);

            bool shortCastle = true;
            bool longCastle = true;

            ulong shortCastleSqaures = white ? whiteShortCastleSquares : blackShortCastleSquares;
            ulong longCastleSquareChecks = white ? whiteLongCastlePieces : blackLongCastlePieces;
            ulong longCastleSquareAttack = white ? whiteLongCastleAttacking : blackLongCastleAttacking;

            ulong occupying = board.Occupying(white);

            // Short: Check for pieces in the way
            if ((shortCastleSqaures & occupying) == 0)
            {
                ulong pieces = shortCastleSqaures;
                while (pieces != 0)
                {
                    // Check if any sqaure is attacked by opponent
                    if (IsSquareAttacked(white, board, BitOperations.TrailingZeroCount(pieces)))
                    {
                        shortCastle = false;
                        break;
                    }

                    pieces &= pieces - 1;
                }
            }
            else
            {
                shortCastle = false;
            }

            // Long castle works a bit different because the last sqaure does not have to be attacked

            // Long: Check for pieces in the way
            if ((longCastleSquareChecks & occupying) == 0)
            {
                ulong pieces = longCastleSquareAttack;
                while (pieces != 0)
                {
                    // Check if any sqaure is attacked by opponent
                    if (IsSquareAttacked(white, board, BitOperations.TrailingZeroCount(pieces)))
                    {
                        longCastle = false;
                        break;
                    }

                    pieces &= pieces - 1;
                }
            }
            else
            {
                longCastle = false;
            }

            return (shortCastle || longCastle, shortCastle, longCastle);
        }

        // White castling
        public static readonly Move whiteShortCastleKing = new(60, 62, 5);
        public static readonly Move whiteShortCastleRook = new(63, 61, 3);
        public static readonly Move whiteLongCastleKing = new(60, 58, 5);
        public static readonly Move whiteLongCastleRook = new(56, 59, 3);

        // Black castling
        public static readonly Move blackShortCastleKing = new(4, 6, 11);
        public static readonly Move blackShortCastleRook = new(7, 5, 9);
        public static readonly Move blackLongCastleKing = new(4, 2, 11);
        public static readonly Move blackLongCastleRook = new(0, 3, 9);

        public static Board ApplyCastle(bool white, ref Board board, bool _short)
        {
            Move king = white ? (_short ? whiteShortCastleKing : whiteLongCastleKing) : (_short ? blackShortCastleKing : blackLongCastleKing);
            Move rook = white ? (_short ? whiteShortCastleRook : whiteLongCastleRook) : (_short ? blackShortCastleRook : blackLongCastleRook);

            if (white)
                board.whiteCastled = true;
            else board.blackCastled = true;

            board = board.MovePiece(king);
            board = board.MovePiece(rook);

            return board;
        }

        public static bool CanPromote(bool white, in Move move, int type) =>
            (white ? type is 1 or 2 or 3 or 4 : type is 7 or 8 or 9 or 10)
            && move.Type == (white ? 0 : 6)
            && (white ? move.End <= 7 : move.End >= 56);

        // Promotion
        public static Board ApplyPromotion(bool white, ref Board board, in Move move, int type)
        {
            board = board.MovePiece(move);

            ulong endMask = 1UL << move.End;

            // Vaporize pawn
            if (white)
                board.whitePawns &= ~endMask;
            else
                board.blackPawns &= ~endMask;

            // Add piece
            switch (type)
            {
                case 1: board.whiteKnights |= endMask; break;
                case 2: board.whiteBishops |= endMask; break;
                case 3: board.whiteRooks |= endMask; break;
                case 4: board.whiteQueens |= endMask; break;

                case 7: board.blackKnights |= endMask; break;
                case 8: board.blackBishops |= endMask; break;
                case 9: board.blackRooks |= endMask; break;
                case 10: board.blackQueens |= endMask; break;
            }

            return board;
        }
    }
}