using ChessEngine;
using Microsoft.AspNetCore.SignalR;

namespace ChessAPi
{
    public class PLayer(UserData data, TimeSpan time)
    {
        public UserData Data { get; set; } = data;

        public TimeSpan Time { get; set; } = time;
    }

    public class Game(string gameId, UserData player1, UserData player2)
    {
        private static readonly bool player1IsWhite = Random.Shared.Next(2) == 0;

        public string GameId { get; set; } = gameId; // roomId

        public PLayer White { get; set; } = new(player1IsWhite ? player1 : player2, new TimeSpan(10, 0, 0));
        public PLayer Black { get; set; } = new(player1IsWhite ? player2 : player1, new TimeSpan(10, 0, 0));

        public bool WhiteToMove { get; set; } = true;
        public DateTime LastMoveAt { get; set; } = DateTime.UtcNow;

        public Board Board { get; set; } = new Board();
    }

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
