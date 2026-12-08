namespace ChessEngine
{
    public record struct Move(int start=0, int end=0, int piece=0)
    {
        public int start = start;
        public int end = end;
        public int piece = piece;
    }

    public struct Board()
    {
        public ulong whitePawns = 0x00FF000000000000;
        public ulong whiteKnights = 0x4200000000000000;
        public ulong whiteBishops = 0x2400000000000000;
        public ulong whiteRooks = 0x8100000000000000;
        public ulong whiteQueens = 0x0800000000000000;
        public ulong whiteKing = 0x1000000000000000;

        public ulong blackPawns = 0x000000000000FF00;
        public ulong blackKnights = 0x0000000000000042;
        public ulong blackBishops = 0x0000000000000024;
        public ulong blackRooks = 0x0000000000000081;
        public ulong blackQueens = 0x0000000000000008;
        public ulong blackKing = 0x0000000000000010;

        public readonly ulong Occupying(bool white)
        {
            return white ?
                whitePawns | whiteKnights | whiteBishops | whiteRooks | whiteQueens | whiteKing
                :
                blackPawns | blackKnights | blackBishops | blackRooks | blackQueens | blackKing;
        }

        public readonly Board MovePiece(Move move)
        {
            Board b = this;

            ulong startMask = 1UL << move.start;
            ulong endMask = 1UL << move.end;

            switch (move.piece < 6 ? 6 : 0)
            {
                case 0:
                    if ((b.whitePawns & endMask) != 0) b.whitePawns ^= endMask;
                    else if ((b.whiteKnights & endMask) != 0) b.whiteKnights ^= endMask;
                    else if ((b.whiteBishops & endMask) != 0) b.whiteBishops ^= endMask;
                    else if ((b.whiteRooks & endMask) != 0) b.whiteRooks ^= endMask;
                    else if ((b.whiteQueens & endMask) != 0) b.whiteQueens ^= endMask;
                    else if ((b.whiteKing & endMask) != 0) b.whiteKing ^= endMask;
                    break;

                case 6:
                    if ((b.blackPawns & endMask) != 0) b.blackPawns ^= endMask;
                    else if ((b.blackKnights & endMask) != 0) b.blackKnights ^= endMask;
                    else if ((b.blackBishops & endMask) != 0) b.blackBishops ^= endMask;
                    else if ((b.blackRooks & endMask) != 0) b.blackRooks ^= endMask;
                    else if ((b.blackQueens & endMask) != 0) b.blackQueens ^= endMask;
                    else if ((b.blackKing & endMask) != 0) b.blackKing ^= endMask;
                    break;
            }

            switch (move.piece)
            {
                case 0: b.whitePawns ^= startMask | endMask; break;
                case 1: b.whiteKnights ^= startMask | endMask; break;
                case 2: b.whiteBishops ^= startMask | endMask; break;
                case 3: b.whiteRooks ^= startMask | endMask; break;
                case 4: b.whiteQueens ^= startMask | endMask; break;
                case 5: b.whiteKing ^= startMask | endMask; break;
                case 6: b.blackPawns ^= startMask | endMask; break;
                case 7: b.blackKnights ^= startMask | endMask; break;
                case 8: b.blackBishops ^= startMask | endMask; break;
                case 9: b.blackRooks ^= startMask | endMask; break;
                case 10: b.blackQueens ^= startMask | endMask; break;
                case 11: b.blackKing ^= startMask | endMask; break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(move.piece));
            }
            return b;
        }
    }

    internal static class Moves
    {
        static Moves() => CalcPawns();

        public static readonly (int row, int col)[] knightMoves =
        [
            (-2, -1),
            (-2,  1),
            (-1, -2),
            (-1,  2),
            ( 1, -2),
            ( 1,  2),
            ( 2, -1),
            ( 2,  1)
        ];

        public static readonly (int row, int col)[] bishopMoves =
        [
            (-1, -1),
            (-1,  1),
            ( 1, -1),
            ( 1,  1)
        ];

        public static readonly (int row, int col)[] rookMoves =
        [
            (-1,  0),
            ( 1,  0),
            ( 0, -1),
            ( 0,  1)
        ];

        public static readonly (int row, int col)[] kingMoves =
        [
            ..bishopMoves,
            ..rookMoves,
        ];

        public static int[][][] WhitePawnMoves { get; private set; } = [];
        public static int[][][] BlackPawnMoves { get; private set; } = [];
        public static int[][][] WhitePawnAttacks { get; private set; } = [];
        public static int[][][] BlackPawnAttacks { get; private set; } = [];
        public static int[][][] KnightMoves { get; private set; } = CalcConstant(knightMoves);
        public static int[][][] BishopMoves { get; private set; } = CalcDirectional(bishopMoves);
        public static int[][][] RookMoves { get; private set; } = CalcDirectional(rookMoves);
        public static int[][][] KingMoves { get; private set; } = CalcConstant(kingMoves);
        public static int[][][] QueenMoves { get; private set; } = CalcQueens();

        private static void CalcPawns()
        {
            WhitePawnMoves = new int[64][][];
            WhitePawnAttacks = new int[64][][];
            BlackPawnMoves = new int[64][][];
            BlackPawnAttacks = new int[64][][];

            for (int i = 0; i < 64; i++)
            {
                List<int> whiteMoves = [];
                List<int> blackMoves = [];
                List<int> whiteAttack = [];
                List<int> blackAttack = [];

                if (i > 7 && i < 56)
                {
                    blackMoves.Add(i + 8);
                    whiteMoves.Add(i - 8);

                    // White home square
                    if (i >= 48 && i <= 55)
                        whiteMoves.Add(i - 16);

                    // Black home square
                    else if (i >= 8 && i <= 15)
                        blackMoves.Add(i + 16);

                    int col = i % 8;
                    if (col != 0)
                    {
                        whiteAttack.Add(i - 9);
                        blackAttack.Add(i + 7);
                    }
                    if (col != 7)
                    {
                        whiteAttack.Add(i - 7);
                        blackAttack.Add(i + 9);
                    }
                }

                WhitePawnMoves[i] = [[.. whiteMoves]];
                WhitePawnAttacks[i] = [[.. whiteAttack]];
                BlackPawnMoves[i] = [[.. blackMoves]];
                BlackPawnAttacks[i] = [[.. blackAttack]];
            }
        }

        private static int[][][] CalcConstant((int row, int col)[] directions)
        {
            int[][][] pieces = new int[64][][];

            for (int i = 0; i < 64; i++)
            {
                int row = i / 8;
                int col = i % 8;

                List<int[]> moves = [];

                foreach (var move in directions)
                {
                    int r = row + move.row;
                    int c = col + move.col;

                    if (r < 0 || r > 7) continue;
                    if (c < 0 || c > 7) continue;

                    moves.Add([r * 8 + c]);
                }

                pieces[i] = [.. moves];
            }

            return pieces;
        }

        private static int[][][] CalcDirectional((int row, int col)[] directions)
        {
            int[][][] pieces = new int[64][][];

            for (int i = 0; i < 64; i++)
            {
                List<int[]> moves = [];

                int row = i / 8;
                int col = i % 8;

                foreach (var move in directions)
                {
                    List<int> direction = [];

                    int r = row;
                    int c = col;

                    while (true)
                    {
                        r += move.row;
                        c += move.col;

                        if (r < 0 || r > 7 || c < 0 || c > 7)
                            break;

                        direction.Add(r * 8 + c);
                    }

                    if (direction.Count > 0)
                        moves.Add([.. direction]);
                }

                pieces[i] = [.. moves];
            }

            return pieces;
        }

        private static int[][][] CalcQueens()
        {
            int[][][] pieces = new int[64][][];

            for (int i = 0; i < 64; i++)
            {
                pieces[i] = new int[RookMoves[i].Length + BishopMoves[i].Length][];

                RookMoves[i].CopyTo(pieces[i], 0);
                BishopMoves[i].CopyTo(pieces[i], RookMoves[i].Length);
            }

            return pieces;
        }
    }
}
