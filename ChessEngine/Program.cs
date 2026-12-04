namespace ChessEngine
{
    public class Program
    {
        public static string SquareToString(int index)
        {
            char file = (char)('a' + index % 8);
            int rank = 8 - index / 8;

            return $"{file}{rank}";
        }

        public static string MoveToString(Move move)
        {
            return $"{SquareToString(move.start)} -> {SquareToString(move.end)}";
        }
        static void Main()
        {
            Console.WriteLine("started");
            Board board = new();

            (Move? move, _) = Calculate.Board(true, board, 5, 5);
            //if (move == null) return;
            //Console.WriteLine($"White: " + MoveToString(move.Value));

            //while (true)
            //{
            //    (Move? move, _) = Calculate.Board(true, board, 5, 5);
            //    if (move == null) break;

            //    board = board.MovePiece(move.Value);
            //    Console.WriteLine($"White: " + MoveToString(move.Value));

            //    (move, _) = Calculate.Board(false, board, 5, 5);
            //    if (move == null) break;

            //    board = board.MovePiece(move.Value);
            //    Console.WriteLine($"Black: " + MoveToString(move.Value));
            //    Console.WriteLine("");
            //}
            //Console.WriteLine("done");
        }


















        //public static string Encode(string input, int move)
        //{
        //    string encoded = "";
        //    foreach (char c in input)
        //    {
        //        if (char.IsLetter(c))
        //        {
        //            int offset = char.IsUpper(c) ? 'A' : 'a';
        //            encoded += (char)((((c - offset + move) % 26 + 26) % 26) + offset);

        //        }
        //        else encoded += c;
        //    }
        //    return encoded;
        //}

        //public static string Decode(string input, int move)
        //{
        //    string decoded = "";
        //    foreach (char c in input)
        //        decoded += Encode(c.ToString(), -move);
        //    return decoded;
        //}

        //string decodedMessage = "funfur";

        //private static Dictionary<char, int> CountLetters(string message)
        //{
        //    Dictionary<char, int> keyValues = [];
        //    foreach (char c in message)
        //    {
        //        if (!char.IsLetter(c)) continue;

        //        keyValues.TryAdd(c, 0);
        //        keyValues[c]++;
        //    }
        //    return keyValues;
        //}
        //static void Main()
        //{
        //    string text = "PPY RZPOP DZQEHLCP OPGPWZAPC OPYVE LWETUO YL ZGPC OP GPTWTRSPTO GLY KTUY NZOP. STU HPPE OLE PPY LLYGLWWPC RPPY SLLDE SPPQE PY PWVP QZFE KLW GTYOPY. OLLCZX EPDE STU KTUY TYGZPC, MPHLLCE STU HLNSEHZZCOPY YZZTE WPPDMLLC PY GPCECZFHE STU YZZTE OP RPRPGPYD OTP PPY RPMCFTVPC TYGZPCE. HTP OPKP EPVDE VLY WPKPY SPPQE OP QCPBFPYETPLYLWJDP MPRCPAPY. SPE HLNSEHZZCO GZZC OP GZWRPYOP ZAOCLNSE TD PYTRXL.";
        //    var sorted = CountLetters(text).OrderByDescending(x => x.Value);
        //    foreach (var item in sorted)
        //    {
        //        int offset = char.IsUpper(item.Key) ? 'A' : 'a';
        //        int move = (item.Key - offset - 4 + 26) % 26;
        //        Console.WriteLine(Decode(text, move));
        //        Console.WriteLine("");
        //    }
        //}
    }
}