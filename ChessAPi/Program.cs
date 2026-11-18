using Microsoft.AspNetCore.SignalR;

namespace ChessAPi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Services registreren
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowFrontend", policy =>
                {
                    policy
                        .WithOrigins("http://localhost:63342")
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });

            builder.Services.AddSignalR();

            var app = builder.Build();

            app.UseRouting();
            app.UseCors("AllowFrontend");

            app.MapHub<ChessHub>("/chessHub");

            app.Run("http://localhost:5000");
        }
    }
    public class UserQueue(string roomName, string playerID, string connectionID)
    {
        public string roomName = roomName;
        public string playerID = playerID;
        public string ConnectionID = connectionID;
    }

    public class Game(string roomName, string player1ID, string player2ID, string board)
    {
        public string RoomName { get; set; } = roomName;
        public string[] Players { get; set; } = { player1ID, player2ID };
        public bool[] Color { get; set; } =
            Random.Shared.Next(2) == 0
                ? [true, false]
                : [false, true];

        public int WhiteTime { get; set; } = 60;
        public int BlackTime { get; set; } = 60;
        public DateTime LastMoveTime { get; set; } = DateTime.UtcNow;

        public bool Finished = false;
        public bool Playing { get; set; } = true;
        public string Board { get; set; } = board;
    }
    public class ChessHub : Hub
    {
        public static List<UserQueue> queue = [];
        public static List<Game> activeGames = [];

        private static UserQueue? GetUserInQueue(string playerID)
        {
            return queue.FirstOrDefault(
                waiter => waiter.playerID == playerID
            );
        }

        private static Game? GetGame(string playerID)
        {
            return activeGames.FirstOrDefault(
                game => game.Players.Contains(playerID)
            );
        }

        public async Task JoinQueue(string playerID)
        {
            try
            {
                if (queue.Count != 0)
                {
                    if (GetUserInQueue(playerID) != null) return;

                    UserQueue waiter = queue[0];
                    string joiner = Context.ConnectionId;
                    try
                    {
                        await Clients.Client(joiner).SendAsync("Connected", waiter.roomName);
                        await Clients.Client(waiter.ConnectionID).SendAsync("Connected", waiter.roomName);

                        queue.RemoveAt(0);
                        Game game = new(waiter.roomName, waiter.playerID, playerID, "rnbqkbnrpppppppp................................PPPPPPPPRNBQKBNR");
                        activeGames.Add(game);
                        _ = StartGameTimer(game);
                    }
                    catch (Exception error)
                    {
                        Console.WriteLine(error);
                    }
                }
                else
                {
                    queue.Add(new UserQueue(Guid.NewGuid().ToString(), playerID, Context.ConnectionId));
                }
            }
            catch (Exception error)
            {
                Console.WriteLine(error);
            }
        }

        public async Task LeaveQueue(string playerID)
        {
            queue.RemoveAll(user => user.playerID == playerID);
        }

        public Task<Game?> LoadGame(string playerID)
        {
            return Task.FromResult(GetGame(playerID));
        }

        public async Task RejoinGroup(string playerID)
        {
            try
            {
                string sender = Context.ConnectionId;
                Game? game = GetGame(playerID);

                if (game != null)
                    await Groups.AddToGroupAsync(sender, game.RoomName);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
        }

        public async Task SendMove(string board, string gameID, string playerID)
        {
            try
            {
                Game? game = GetGame(playerID);

                if (game != null)
                {
                    if (game.Color[Array.IndexOf(game.Players, playerID)] == game.Playing)
                    {
                        game.Board = board;
                        game.Playing = !game.Playing;
                    }
                    else return;
                }

                await Clients.OthersInGroup(gameID).SendAsync("GetMoves", game);
            }
            catch (Exception error)
            {
                Console.WriteLine(error);
            }
        }

        private async Task StartGameTimer(Game game)
        {
            while (!game.Finished)
            {
                await Task.Delay(1000);

                double remaining = game.Playing
                    ? game.WhiteTime -= 1
                    : game.BlackTime -= 1;

                if (remaining <= 0)
                {
                    game.Finished = true;

                    Console.WriteLine(game.RoomName);

                    await Clients.Group(game.RoomName)
                        .SendAsync("TimeOut", game.Playing);

                    break;
                }
            }
        }
    }
}
