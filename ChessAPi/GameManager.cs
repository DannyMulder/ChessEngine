using ChessEngine;
using Microsoft.AspNetCore.SignalR;

namespace ChessAPi
{
    public class PublicPlayer(Player player)
    {
        public string Username { get; set; } = player.Data.Username;
        public int Elo { get; set; } = player.Data.Elo;
    }

    public class PublicGameClock(GameClock clock)
    {
        // Not supporting Milliseconds, Hours and Days. Change to TimeSpan later. Front-end should display
        public double WhiteTime { get; set; } = clock.NonUpdatableTime(true).TotalSeconds;
        public double BlackTime { get; set; } = clock.NonUpdatableTime(false).TotalSeconds;

        public DateTime LastMoveAt { get; set; } = clock.LastMoveAt;
        public bool WhiteToMove { get; set; } = clock.WhiteToMove;
    }

    public class PublicGameInfo(Game game, string token) // Should be used to send game information to clients without exposing sensitive data using static ChessAPi.GameClock;
    {
        public string GameId { get; set; } = game.GameId;
        public PublicPlayer White { get; set; } = new PublicPlayer(game.White);
        public PublicPlayer Black { get; set; } = new PublicPlayer(game.Black);
        public PublicGameClock Clock { get; set; } = new PublicGameClock(game.Clock);
        public Board Board { get; set; } = game.Board;
        public Move LastMove { get; set; } = game.LastMove;
        public bool IsWhite { get; set; } = game.White.Data.Token == token;
    }

    public class Player(UserData data)
    {
        public UserData Data { get; set; } = data;
        public string? ConnectionId { get; set; } = null;
    }

    public class GameClock()
    {
        public TimeSpan WhiteTime { get; set; } = TimeSpan.FromMinutes(10);
        public TimeSpan BlackTime { get; set; } = TimeSpan.FromMinutes(10);

        public DateTime LastMoveAt { get; set; } = DateTime.UtcNow;
        public bool WhiteToMove { get; set; } = true;

        public bool IsExpired()
        {
            TimeSpan elapsed = DateTime.UtcNow - LastMoveAt;

            TimeSpan remaining = WhiteToMove
                ? WhiteTime - elapsed
                : BlackTime - elapsed;

            return remaining <= TimeSpan.Zero;
        }

        public TimeSpan NonUpdatableTime(bool white)
        {
            if (WhiteToMove != white)
                return white ? WhiteTime : BlackTime;

            TimeSpan elapsed = DateTime.UtcNow - LastMoveAt;

            return white ? WhiteTime - elapsed : BlackTime - elapsed;
        }

        public TimeSpan UpdateTime() // Return time of players turn
        {
            TimeSpan elapsed = DateTime.UtcNow - LastMoveAt;

            if (WhiteToMove)
                WhiteTime -= elapsed;
            else
                BlackTime -= elapsed;

            LastMoveAt = DateTime.UtcNow;

            return WhiteToMove ? WhiteTime : BlackTime;
        }
    }

    public class Game
    {
        public string GameId { get; set; }

        public Player White { get; set; }
        public Player Black { get; set; }

        public GameClock Clock { get; set; } = new GameClock();
        public Board Board { get; set; } = new Board();
        public Move LastMove { get; set; }

        public string? DrawOfferedByUserToken { get; set; }

        public Game(string gameId, UserData player1, UserData player2)
        {
            GameId = gameId;

            bool player1IsWhite = Random.Shared.Next(2) == 0;

            White = new Player(player1IsWhite ? player1 : player2);

            Black = new Player(player1IsWhite ? player2 : player1);
        }
    }

    public record GameEnded(string Message, bool? Winner, GameEndReason Reason);
    public enum GameEndReason
    {
        None = 0,

        // Win
        Checkmate,
        Resignation,
        Timeout,
        Abandonment,

        // Draw
        DrawByAgreement,
        Stalemate,
        InsufficientMaterial,
        ThreefoldRepetition,
        FiftyMoveRule,
        TimeoutVsInsufficientMaterial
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

        public async Task RejoinGame(Game? game, string connectionId, string token)
        {
            if (game != null)
            {
                if (game.White.Data.Token == token)
                {
                    game.White.ConnectionId = connectionId;
                }
                else if (game.Black.Data.Token == token)
                {
                    game.Black.ConnectionId = connectionId;
                }
                else
                {
                    await hub.Clients.Client(connectionId).SendAsync("ReceiveMessage", "Now spectating");
                }

                await hub.Groups.AddToGroupAsync(connectionId, game.GameId);
            }
        }

        public async Task EndGame(Game game, GameEnded matchData)
        {
            if (game == null) return;
            // Database updating (with matchData)

            //
            await hub.Clients.Group(game.GameId).SendAsync("GameEnded", matchData.Message);
            Remove(game);
        }
    }

    public class GameMonitor(
        GameManager gameManager
    ) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                foreach (var game in gameManager.ActiveGames.ToList())
                {
                    if (game == null) continue;

                    if (!game.Clock.IsExpired())
                        continue;

                    _ = gameManager.EndGame(
                        game,
                        new GameEnded(
                            $"{(!game.Clock.WhiteToMove ? "white" : "black")} won by timeout",
                            !game.Clock.WhiteToMove,
                            GameEndReason.Timeout
                        ));

                    gameManager.ActiveGames.Remove(game);
                }
            }
        }
    }
}