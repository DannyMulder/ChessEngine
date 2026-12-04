using ChessEngine;
using Microsoft.AspNetCore.SignalR;

namespace ChessAPi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Services registreren
            //builder.Services.AddCors(options =>
            //{
            //    options.AddPolicy("AllowFrontend", policy =>
            //    {
            //        policy
            //            .WithOrigins("https://205264.leverhet.in");
            //            //.AllowAnyHeader()
            //            //.AllowAnyMethod()
            //            //.AllowCredentials();
            //    });
            //});
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowFrontend", policy =>
                {
                    policy
                        .WithOrigins("https://205264.leverhet.in")
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });

            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.IncludeFields = true;

                options.SerializerOptions.NumberHandling =
                    System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString;
            });

            builder.Services.AddSignalR();

            var app = builder.Build();

            app.UseRouting();
            app.UseCors("AllowFrontend");

            app.MapPost("/EngineMove", (RequestEngineMove request) =>
            {
                Board newBoard = new();
                if (request.Move != new Move())
                {
                    if (!Calculate.GetAllMoves(!request.White, request.Board)
                    .Any(move => move.start == request.Move.start && move.end == request.Move.end))
                    {
                        return Results.BadRequest();
                    }

                    newBoard = request.Board.MovePiece(request.Move);
                }
                else newBoard = request.Board;

                (Move? move, double score) = Calculate.Board(
                    request.White,
                    newBoard,
                    request.Depth,
                    request.ThinkingTime
                );

                if (move == null)
                    return Results.BadRequest();
                if (double.IsInfinity(score))
                    score = 0;

                //Console.WriteLine(ChessEngine.Program.MoveToString(move ?? new Move(0, 0, 0)));

                return Results.Ok(new EngineMoveResponse(
                    newBoard.MovePiece(move ?? new Move()),
                    score
                ));
            });

            app.MapPost("/LegalMoves", (RequestLegalMoves request) =>
            {
                List<Move> moves = Calculate.GetAllMoves(request.White, request.Board);

                moves.RemoveAll(move =>
                    Calculate.IsSquareAttacked(
                        request.White,
                        request.Board.MovePiece(move)
                    )
                );

                return moves;
            });

            app.MapHub<ChessHub>("/chessHub");

            app.Run();
        }

        public record RequestEngineMove(bool White, Board Board, Move Move, int Depth, int ThinkingTime);
        public record EngineMoveResponse(Board Board, double Score);
        public record RequestLegalMoves(bool White, Board Board);
    }
    public class UserQueue(string roomName, string playerID, string connectionID)
    {
        public string roomName = roomName;
        public string playerID = playerID;
        public string ConnectionID = connectionID;
    }

    public class Game(string roomName, string player1ID, string player2ID, Board board)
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
        public Board Board { get; set; } = board;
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
                        Game game = new(waiter.roomName, waiter.playerID, playerID, new Board());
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

        public async Task SendMove(Board board, string gameID, string playerID)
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
