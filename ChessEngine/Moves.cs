namespace ChessEngine
{
    public struct Board()
    {
        public ulong whitePawns = 0x00FF000000000000;
        public ulong whiteKnights = 0x2400000000000000;
        public ulong whiteBishops = 0x4200000000000000;
        public ulong whiteRooks = 0x8100000000000000;
        public ulong whiteQueen = 0x0800000000000000;
        public ulong whiteKing = 0x1000000000000000;

        public ulong blackPawns = 0x000000000000FF00;
        public ulong blackKnights = 0x0000000000000024;
        public ulong blackBishops = 0x0000000000000042;
        public ulong blackRooks = 0x0000000000000081;
        public ulong blackQueen = 0x0000000000000008;
        public ulong blackKing = 0x0000000000000010;

        public readonly ulong[] GetVariables(bool white)
        {
            return white
                ?
                [whitePawns,whiteKnights,whiteBishops,whiteRooks,whiteQueen,whiteKing]
                :
                [blackPawns,blackKnights,blackBishops,blackRooks,blackQueen,blackKing];
        }
    }

    internal class Moves()
    {
        public static ulong[] WhitePawnMovesMove = CalcPawns("white", "move");
        public static ulong[] BlackPawnMovesMove = CalcPawns("black", "move");
        public static ulong[] WhitePawnMovesAttack = CalcPawns("white", "attack");
        public static ulong[] BlackPawnMovesAttack = CalcPawns("black", "attack");
        public static ulong[] KnightMoves = new ulong[64];
        public static ulong[] BishopMoves = new ulong[64];
        public static ulong[] RookMoves = new ulong[64];
        public static ulong[] KingMoves = new ulong[64];
        public static ulong[] QueenMoves = InitializeQueen();

        public static ulong[] GetVariablesFromBoard(bool white, Board board)
        {
            return white
                ?
                [
            board.whitePawns,
            board.whiteKnights,
            board.whiteBishops,
            board.whiteRooks,
            board.whiteQueen,
            board.whiteKing
                ]
                :
                [
            board.blackPawns,
            board.blackKnights,
            board.blackBishops,
            board.blackRooks,
            board.blackQueen,
            board.blackKing
                ];
        }

        private static ulong[] InitializeQueen()
        {
            ulong[] moves = new ulong[64];

            for (int i = 0; i < 64; i++)
            {
                moves[i] = BishopMoves[i] | RookMoves[i];
            }

            return moves;
        }

        private static ulong[] CalcPawns(string color, string direction)
        {
            ulong[] moves = new ulong[64];

            for (int i = 0; i < 64; i++)
            {
                if (direction == "move")
                {
                    if (color == "white" && i >= 8 && i <= 55)
                    {
                        moves[i] = 1UL << i >> 8;

                        if (i >= 47 && i <= 55)
                            moves[i] = (1UL << i >> 8) | (1UL << i >> 16);
                    }

                    else if (color == "black" && i >= 8 && i <= 55)
                    {
                        moves[i] = (1UL << i) << 8;

                        if (i >= 47 && i <= 55)
                            moves[i] = (1UL << i << 8) | (1UL << i << 16);
                    }
                }
                else
                {

                }
            }

            return moves;
        }

        private static void CalcKnights()
        {

        }
    }
}
