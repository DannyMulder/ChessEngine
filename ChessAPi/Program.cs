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
        //                   HELPERS
        // ═══════════════════════════════════════════
        private bool GetCheckToken(out string token)
        {
            token = Context.GetHttpContext()?
               .Request.Query["token"].ToString() ?? "";

            return token != "";
        }

        private bool GetGameAndToken(out Game game, out string token)
        {
            string _token = Context.Items["token"] as string ?? "";
            Game? _game = gameManager.GetGameByToken(_token);

            if (_game == null || _token == "")
            {
                game = default!;
                token = default!;
                return false;
            }

            game = _game;
            token = _token;
            return true;
        }

        // ═══════════════════════════════════════════
        //            CONNECTION MANAGEMENT
        // ═══════════════════════════════════════════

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
                Context.Items["connectionId"] = Context.ConnectionId;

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
            if (!GetGameAndToken(out Game game, out string token))
                return;

            await gameManager.RejoinGame(game, Context.ConnectionId, token);

            await Clients.Caller.SendAsync("Join", new PublicGameInfo(game, token));
        }

        // ═══════════════════════════════════════════
        //               GAME MANAGEMENT
        // ═══════════════════════════════════════════

        public async Task SendMove(Move move)
        {
            // Check if its the clients game
            if (!GetGameAndToken(out Game game, out string token))
            {
                await Clients.Caller.SendAsync("ReceiveMessage", "This is not your game.");
                return;
            }

            // Check if it's the player's turn
            if (game.Clock.WhiteToMove && game.White.Data.Token != token || !game.Clock.WhiteToMove && game.Black.Data.Token != token)
            {
                await Clients.Caller.SendAsync("ReceiveMessage", "It's not your turn.");
                return;
            }

            // Check for timeout
            if (game.Clock.UpdateTime() <= TimeSpan.Zero)
            {
                await Clients.Group(game.GameId).SendAsync("GameEnded", new GameEnded($"{(!game.Clock.WhiteToMove ? "white" : "black")} won by timeout", !game.Clock.WhiteToMove, GameEndReason.Timeout));
                return;
            }

            // Check if the move is valid
            if (!Calculate.GetAllMoves(game.Clock.WhiteToMove, game.Board).Exists(_move => _move == move))
            {
                await Clients.Caller.SendAsync("ReceiveMessage", "Not a valid move.");
                return;
            }

            // Update board
            game.Board = game.Board.MovePiece(move);

            // Check for checkmate or pat
            if (Calculate.GetAllMoves(!game.Clock.WhiteToMove, game.Board).Count == 0) // Opponent
            {
                if (Calculate.IsSquareAttacked(!game.Clock.WhiteToMove, game.Board)) // Opponent
                {
                    bool color = game.Clock.WhiteToMove;
                    await Clients.Group(game.GameId).SendAsync("GameEnded", new GameEnded($"{(color ? "white" : "black")} won by checkmate", color, GameEndReason.Checkmate));
                }
                else
                {
                    await Clients.Group(game.GameId).SendAsync("GameEnded", new GameEnded($"Draw by stalemate", null, GameEndReason.Stalemate));
                }
            }

            // Switch Side
            game.Clock.WhiteToMove = !game.Clock.WhiteToMove;

            // Return the game to the group
            var caller = new PublicGameInfo(game, token);
            var senders = new PublicGameInfo(game, caller.IsWhite ? game.Black.Data.Token : game.White.Data.Token);

            await Clients.Caller.SendAsync("ReceiveGame", caller);
            await Clients.OthersInGroup(game.GameId).SendAsync("ReceiveGame", senders);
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

        public record GameEnded(string Message, bool? Winner, GameEndReason Reason);

        public async Task Resign()
        {
            if (!GetGameAndToken(out Game game, out string token))
                return;

            bool color = game.White.Data.Token != token;
            await Clients.Group(game.GameId).SendAsync("GameEnded", new GameEnded($"{(color ? "white" : "black")} won by resignation", color, GameEndReason.Resignation));
            gameManager.Remove(game);
        }

        public async Task Draw()
        {
            if (!GetGameAndToken(out Game game, out string token))
                return;

            if (game.DrawOfferedByUserToken != null) return;

            await Clients.OthersInGroup(game.GameId).SendAsync("DrawOffered");
        }

        public async Task RespondToDraw(bool accepted)
        {
            if (!GetGameAndToken(out Game game, out _))
                return;

            if (accepted)
            {
                await Clients.Group(game.GameId).SendAsync("GameEnded", new GameEnded("Draw by agreement", null, GameEndReason.DrawByAgreement));
            }
            else
            {
                game.DrawOfferedByUserToken = null;
                await Clients.Group(game.GameId).SendAsync("CancelDraw");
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