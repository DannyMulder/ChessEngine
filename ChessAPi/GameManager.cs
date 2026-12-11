using ChessEngine;
using Microsoft.AspNetCore.SignalR;

namespace ChessAPi
{
    public class PLayer(UserData data, TimeSpan time)
    {
        public UserData Data { get; set; } = data;

        public TimeSpan Time { get; set; } = time;
    }

    public class PublicPlayer(PLayer player)
    {
        public string Username { get; set; } = player.Data.Username;
        public int Elo { get; set; } = player.Data.Elo;
        public TimeSpan Time { get; set; } = player.Time;
    }

    public class Game
    {
        public string GameId { get; set; }

        public PLayer White { get; set; }
        public PLayer Black { get; set; }

        public bool WhiteToMove { get; set; } = true;
        public DateTime LastMoveAt { get; set; } = DateTime.UtcNow;
        public Board Board { get; set; } = new Board();

        public Game(string gameId, UserData player1, UserData player2)
        {
            GameId = gameId;

            bool player1IsWhite = Random.Shared.Next(2) == 0;

            White = new PLayer(
                player1IsWhite ? player1 : player2,
                TimeSpan.FromMinutes(10));

            Black = new PLayer(
                player1IsWhite ? player2 : player1,
                TimeSpan.FromMinutes(10));
        }
    }

    public class PublicGameInfo(Game game, string token) // Should be used to send game information to clients without exposing sensitive data
    {
        public string GameId { get; set; } = game.GameId;
        public PublicPlayer White { get; set; } = new PublicPlayer(game.White);
        public PublicPlayer Black { get; set; } = new PublicPlayer(game.Black);
        public bool WhiteToMove { get; set; } = game.WhiteToMove;
        public Board Board { get; set; } = game.Board;
        public bool IsWhite { get; set; } = game.White.Data.Token == token;
    }

    //public class PublicGameInfo // Should be used to send game information to clients without exposing sensitive data
    //{
    //    public string GameId { get; set; }
    //    public PublicPlayer White { get; set; }
    //    public PublicPlayer Black { get; set; }
    //    public bool WhiteToMove { get; set; }
    //    public Board Board { get; set; }
    //    public bool IsWhite { get; set; }

    //    public PublicGameInfo(Game game, string token)
    //    {
    //        GameId = game.GameId;
    //        White = new PublicPlayer(game.White);
    //        Black = new PublicPlayer(game.Black);
    //        WhiteToMove = game.WhiteToMove;
    //        Board = game.Board;
    //        IsWhite = WhiteToMove ? game.White.Data.Token == token : game.Black.Data.Token == token;
    //    }
    //}

    public class GameManager(
        IHubContext<ChessHub> hub
    )
    {
        public List<Game> ActiveGames { get; private set; } = [];

        public void Add(Game game) => ActiveGames.Add(game);

        public void Remove(Game game) => ActiveGames.Remove(game);

        public Game? GetGameByToken(string token) => ActiveGames.FirstOrDefault(game => game.White.Data.Token == token || game.Black.Data.Token == token);

        public Game? GetGameByGameId(string gameId) => ActiveGames.FirstOrDefault(game => game.GameId == gameId);

        public Game? RejoinGame(string connectionId, string token)
        {
            Game? game = GetGameByToken(token);

            if (game != null)
            {
                hub.Groups.AddToGroupAsync(connectionId, game.GameId);
            }

            return game;
        }
    }

    public class GameMonitor(
        IHubContext<ChessHub> hub
    ) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // Controleer actieve games

                await Task.Delay(1000, stoppingToken);
            }
        }
    }
}
