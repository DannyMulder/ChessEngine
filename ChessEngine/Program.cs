using System.Security.Cryptography;
using System.Text;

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
            return $"{SquareToString(move.Start)} -> {SquareToString(move.End)}";
        }
        //static void Main()
        //{
        //    Console.WriteLine("started");
        //    Board board = new();

        //    (Move? move, _) = Calculate.Board(true, board, 5, 5);
        //    //if (move == null) return;
        //    //Console.WriteLine($"White: " + MoveToString(move.Value));

        //    //while (true)
        //    //{
        //    //    (Move? move, _) = Calculate.Board(true, board, 5, 5);
        //    //    if (move == null) break;

        //    //    board = board.MovePiece(move.Value);
        //    //    Console.WriteLine($"White: " + MoveToString(move.Value));

        //    //    (move, _) = Calculate.Board(false, board, 5, 5);
        //    //    if (move == null) break;

        //    //    board = board.MovePiece(move.Value);
        //    //    Console.WriteLine($"Black: " + MoveToString(move.Value));
        //    //    Console.WriteLine("");
        //    //}
        //    //Console.WriteLine("done");
        //}


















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

        //public static char[] EncryptXor(string input, string key)
        //{
        //    char[] output = new char[input.Length];
        //    for (int i = 0; i < input.Length; i++)
        //    {
        //        output[i] = (char)(input[i] ^ key[i % key.Length]);
        //    }
        //    return output;
        //}

        public static void Main()
        {
            string[] wordList = [];
            string[] hashList = [];

            foreach (var hash in hashList)
                foreach (var word in hashList)
                {
                    byte[] newHash = MD5.HashData(Encoding.UTF8.GetBytes(word));
                    if (hash == newHash.ToString())
                    {
                        Console.WriteLine(word + " is " + BitConverter.ToString(newHash));
                        break;
                    }
                }
        }
    }
}