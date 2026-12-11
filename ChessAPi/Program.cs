using ChessEngine;
using Microsoft.AspNetCore.SignalR;
using System.ComponentModel;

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
                        .WithOrigins("https://205264.leverhet.in", "http://localhost:63342")
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });

            builder.Services.AddSignalR()
                .AddJsonProtocol(options =>
                {
                    options.PayloadSerializerOptions.IncludeFields = true;

                    options.PayloadSerializerOptions.NumberHandling =
                        System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString |
                        System.Text.Json.Serialization.JsonNumberHandling.WriteAsString;
                });

            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.IncludeFields = true;

                options.SerializerOptions.NumberHandling =
                    System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString |
                    System.Text.Json.Serialization.JsonNumberHandling.WriteAsString;
            });

            builder.Services.AddSignalR();

            builder.Services.AddSingleton<QueueManager>();
            builder.Services.AddSingleton<GameManager>();
            builder.Services.AddHostedService<GameMonitor>();

            var app = builder.Build();

            app.UseRouting();
            app.UseCors("AllowFrontend");

            app.MapChessEndpoints();

            app.Run();
        }
    }
    public class ChessHub(GameManager gameManager, QueueManager queueManager) : Hub
    {
        // ═══════════════════════════════════════════
        //            CONNECTION MANAGEMENT
        // ═══════════════════════════════════════════
        private bool GetCheckToken(out string token)
        {
            token = Context.GetHttpContext()?
               .Request.Query["token"].ToString() ?? "";

            return token != "";
        }
        public override async Task OnConnectedAsync()
        {
            if (GetCheckToken(out string token))
            {
                var (exists, result) = await Database.CheckUserExist("userValidation", token);

                if (!exists)
                {
                    await Clients.Caller.SendAsync("ReceiveMessage", result?.Error ?? "An error occurred.");
                    Context.Abort();
                    return;
                }

                Context.Items["token"] = token;


                await base.OnConnectedAsync();
            }
            else
            {
                await Clients.Caller.SendAsync("ReceiveMessage", "No token provided.");
                Context.Abort();
                return;
            }
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (GetCheckToken(out string token))
            {
                Queue? inQueue = queueManager.GetQueue(token);
                if (inQueue != null)
                    queueManager.Queues.Remove(inQueue);
            }
            else
            {
                await Clients.Caller.SendAsync("ReceiveMessage", "No token provided.");
            }

            await Clients.Caller.SendAsync("ReceiveMessage", "Disconnected from the server.");

            await base.OnDisconnectedAsync(exception);
        }

        // ═══════════════════════════════════════════
        //               LOBBY MANAGEMENT
        // ═══════════════════════════════════════════
        public async Task<bool> Queue(string token)
        {
            return await queueManager.HandleQueue(Context.ConnectionId, token);
        }

        // ═══════════════════════════════════════════
        //              REJOIN MANAGEMENT
        // ═══════════════════════════════════════════
        public async Task Rejoin()
        {
            string token = Context.Items["token"] as string ?? "";

            Game? game = gameManager.RejoinGame(Context.ConnectionId, token);

            if (game != null)
            {
                await Clients.Caller.SendAsync("Join", new PublicGameInfo(game, token));
            }
        }

        // ═══════════════════════════════════════════
        //               GAME MANAGEMENT
        // ═══════════════════════════════════════════

        public async Task SendMove(Move move)
        {
            string token = Context.Items["token"] as string ?? "";

            Game? game = gameManager.GetGameByToken(token);

            if (game != null)
            {
                // Check if the move is valid
                if (!Calculate.GetAllMoves(game.WhiteToMove, game.Board).Exists(_move => _move == move))
                {
                    await Clients.Caller.SendAsync("ReceiveMessage", "Not a valid move.");
                    return;
                }

                // Check if it's the player's turn
                if (game.WhiteToMove && game.White.Data.Token == token)
                {
                    game.WhiteToMove = false;
                }
                else if (!game.WhiteToMove && game.Black.Data.Token == token)
                {
                    game.WhiteToMove = true;
                }
                else
                {
                    await Clients.Caller.SendAsync("ReceiveMessage", "It's not your turn.");
                    return;
                }

                //DateTime now = DateTime.UtcNow;
                //TimeSpan elapsed = now - game.LastMoveAt;

                //if (isWhite)
                //    game.White.Time -= elapsed;
                //else
                //    game.Black.Time -= elapsed;

                //game.LastMoveAt = now;

                // Update board
                game.Board = game.Board.MovePiece(move);

                // Return the game to the group

                var caller = new PublicGameInfo(game, token);
                var senders = new PublicGameInfo(game, caller.IsWhite ? game.Black.Data.Token : game.White.Data.Token);

                await Clients.Caller.SendAsync("ReceiveGame", caller);
                await Clients.OthersInGroup(game.GameId).SendAsync("ReceiveGame", senders);
            }
            else
            {
                await Clients.Caller.SendAsync("ReceiveMessage", "This is not your game.");
            }
        }

        public enum GameEndReason
        {
            None = 0,

            // Winst / Verlies (Decisive)
            Checkmate,              // Schaakmat
            Resignation,            // Opgave
            Timeout,                // Door de vlag gegaan (tijd op)
            Abandonment,            // Verbinding verbroken en niet op tijd teruggekomen

            // Remise (Draws)
            DrawByAgreement,        // Remise overeengekomen
            Stalemate,              // Pat (geen geldige zetten meer, maar niet schaak)
            InsufficientMaterial,   // Onvoldoende materiaal om mat te zetten (bijv. Koning tegen Koning)
            ThreefoldRepetition,    // Drie keer dezelfde stelling
            FiftyMoveRule,          // 50 zetten zonder slagzet of pionzet
            TimeoutVsInsufficientMaterial // Tijd is op, maar de tegenstander heeft niet genoeg stukken om mat te zetten
        }


        public async Task Resign() {
            string token = Context.Items["token"] as string ?? "";
        
            Game? game = gameManager.GetGameByToken(token);

            if (game != null) {
                bool color = game.White.Data.Token != token;
                await Client.Group(game.GameId).SendAsync("GameEnded", new { Message = $"{color} won by resignation", Winner = color, Reason = "Resignation" });
                gameManager.Remove(game);
            }
        }

        public async Task Draw() {
            string token = Clients.Items["token"] as string ?? "";

            Game? game = gameManager.GetGameByToken(token);

            if (game != null) {
                Clients.OthersInGroup(game.GameId).SendAsync("DrawOffered");
            }
        }

        public async Task RespondToDraw(bool accepted) {
            string token = Client.Items["token"] as string ?? "";

            Game? game = gameManager.GetGameByToken(token);

            if (game != null) {
                if (accepted) {
                    await Clients.Group(game.GameId).SendAsync("GameEnded", new { Message = "Draw by agreement", Winner = null, Reason = "Remise" });
                }
        }

        // ═══════════════════════════════════════════
        //       AN EMPTY VOID JUST LIKE MY SOUL
        // ═══════════════════════════════════════════
    }

    public static class EndpointMappings
    {
        public static void MapChessEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapGet("/Status", () =>
            {
                return Results.Ok("Chessical API is running!");

            });

            app.MapPost("/EngineMove", async (EngineRequest request) =>
            {
                var (madeMove, move, engineBoard, score) =
                    await GeneralGameplayManager.EngineMove(
                        request.White,
                        request.Board,
                        request.Depth,
                        request.ThinkTime
                    );

                return Results.Ok(new
                {
                    MadeMove = madeMove,
                    Move = move,
                    NewBoard = madeMove ? engineBoard : request.Board,
                    Score = score
                });
            });

            app.MapPost("/LegalMoves", (LegalMovesRequest request) =>
            {
                return Results.Ok(GeneralGameplayManager.GetLegalMoves(request.White, request.Board));
            });

            app.MapPost("/UpdateBoard", (UpdateBoardRequest request) =>
            {
                return Results.Ok(request.Board.MovePiece(request.Move));
            });

            app.MapHub<ChessHub>("/chessHub");
        }

        public record EngineRequest(bool White, Board Board, int Depth, int ThinkTime);
        public record LegalMovesRequest(bool White, Board Board);
        public record UpdateBoardRequest(Board Board, Move Move);
    }
}