using ChessEngine;
using Microsoft.AspNetCore.SignalR;
using System.Numerics;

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

            app.UseExceptionHandler(errorApp =>
            {
                errorApp.Run(async context =>
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsync("Invalid request.");
                });

            });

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

        private bool GetGameByTokenAndToken(out Game game, out string token)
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

        private bool GetGameByGameIdAndToken(string gameId, out Game game, out string token, out bool owner)
        {
            string _token = Context.Items["token"] as string ?? "";
            Game? _game = gameManager.GetGameByGameId(gameId);

            if (_game == null || _token == "")
            {
                game = default!;
                token = default!;
                owner = default!;
                return false;
            }

            owner = _game.White.Data.Token == _token || _game.Black.Data.Token == _token;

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
                var (exists, result) = await Database.CheckUserExist(token);

                if (!exists)
                {
                    await Clients.Caller.SendAsync("ReceiveMessage", result?.Error ?? "An error occurred.");
                    Context.Abort();
                    return;
                }

                //Game? game = gameManager.GetGameByToken(token);

                //if (game != null)
                //{
                //    await Clients.Group(game.GameId).SendAsync("Disconnected");
                //}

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

                //Game? game = gameManager.GetGameByToken(token);

                //if (game != null)
                //{
                //    await Clients.Group(game.GameId).SendAsync("Reconnected", );
                //}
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

        // REMOVE AFTER TESTING

        public void RestartGames()
        {
            gameManager.ActiveGames.Clear();
            Clients.All.SendAsync("ReceiveMessage", "Server got restarted.");
        }

        // ═══════════════════════════════════════════
        //              REJOIN MANAGEMENT
        // ═══════════════════════════════════════════
        public async Task Rejoin(string gameId)
        {
            if (!GetGameByGameIdAndToken(gameId, out Game game, out string token, out bool owner))
                return;

            await gameManager.RejoinGame(game, Context.ConnectionId, token);

            if (owner)
            {
                await Clients.Caller.SendAsync("ReceiveGame", new PublicGameInfo(game, token), GeneralGameplayManager.GetLegalMoves(game.White.Data.Token == token, game.Board));
            }
            else
            {
                List<Move> moves = [];
                await Clients.Caller.SendAsync("ReceiveGame", new PublicGameInfo(game, token), moves);
            }
        }

        // ═══════════════════════════════════════════
        //               GAME MANAGEMENT
        // ═══════════════════════════════════════════
        public async Task SendMove(Move move, int promotionType)
        {
            // Check if its the clients game
            if (!GetGameByTokenAndToken(out Game game, out string token))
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
                await gameManager.EndGame(game, new GameEnded($"{(!game.Clock.WhiteToMove ? "white" : "black")} won by timeout", !game.Clock.WhiteToMove, GameEndReason.Timeout));
                return;
            }

            // Check if the move is valid
            if (!GeneralGameplayManager.GetLegalMoves(game.Clock.WhiteToMove, game.Board).Exists(_move => _move == move))
            {
                await Clients.Caller.SendAsync("ReceiveMessage", "Not a legal move.");
                return;
            }

            // Update LastMove
            game.LastMove = move;

            //Check if move was a castle move
            var (didCastle, casteledBoard) = GeneralGameplayManager.MoveWasCastle(game.Clock.WhiteToMove, game.Board, move);
            var (didPromote, promotedBoard) = GeneralGameplayManager.MoveWasPromotion(game.Clock.WhiteToMove, game.Board, move, game.Clock.WhiteToMove ? 4 : 10);

            // Update Board
            if (didCastle)
                game.Board = casteledBoard;
            else if (didPromote)
                game.Board = promotedBoard;
            else
                game.Board = game.Board.MovePiece(move);

            // Check for checkmate or pat
            //Console.WriteLine(game.Clock.WhiteToMove + ", MOVES: " + GeneralGameplayManager.GetLegalMoves(!game.Clock.WhiteToMove, game.Board).Count);
            if (GeneralGameplayManager.GetLegalMoves(!game.Clock.WhiteToMove, game.Board).Count == 0) // Opponent
            {
                if (Calculate.IsSquareAttacked(!game.Clock.WhiteToMove, game.Board,
                    BitOperations.TrailingZeroCount(
                        !game.Clock.WhiteToMove ? game.Board.whiteKing : game.Board.blackKing
                        )
                    )) // Opponent
                {
                    bool color = game.Clock.WhiteToMove;
                    await gameManager.EndGame(game, new GameEnded($"{(color ? "white" : "black")} won by checkmate", color, GameEndReason.Checkmate));
                }
                else
                {
                    await gameManager.EndGame(game, new GameEnded($"Draw by stalemate", null, GameEndReason.Stalemate));
                }
            }

            // Switch Side
            game.Clock.WhiteToMove = !game.Clock.WhiteToMove;

            // Connection Id from opponent
            string? connectionId = game.White.Data.Token == token ? game.Black.ConnectionId : game.White.ConnectionId;

            // Remove Debris
            if (game.DrawOfferedByUserToken != null && game.DrawOfferedByUserToken != token)
            {
                await Clients.Caller.SendAsync("RemoveDrawPop-up");
                if (connectionId != null)
                {
                    await Clients.Client(connectionId).SendAsync("RemoveDrawPop-up");
                }

                game.DrawOfferedByUserToken = null;
            }

            // Return the game to the group
            var caller = new PublicGameInfo(game, token);
            var sender = new PublicGameInfo(game, caller.IsWhite ? game.Black.Data.Token : game.White.Data.Token);

            await Clients.Caller.SendAsync(
                "ReceiveGame",
                caller,
                GeneralGameplayManager.GetLegalMoves(caller.IsWhite, caller.Board)
            );

            await Clients.Client(connectionId!).SendAsync(
                "ReceiveGame",
                sender,
                GeneralGameplayManager.GetLegalMoves(sender.IsWhite, sender.Board)
            );

            List<Move> moves = [];
            await Clients.GroupExcept(
                game.GameId,
                [Context.ConnectionId, connectionId!]
            ).SendAsync("ReceiveGame", sender, moves);
        }

        public async Task Resign()
        {
            if (!GetGameByTokenAndToken(out Game game, out string token))
                return;

            bool color = game.White.Data.Token != token;
            await gameManager.EndGame(game, new GameEnded($"{(color ? "white" : "black")} won by resignation", color, GameEndReason.Resignation));
        }

        public async Task Draw()
        {
            if (!GetGameByTokenAndToken(out Game game, out string token))
                return;

            if (game.DrawOfferedByUserToken != null) return;
            game.DrawOfferedByUserToken = token;

            string? connectionId = game.White.Data.Token == token ? game.Black.ConnectionId : game.White.ConnectionId;
            if (connectionId != null)
            {
                await Clients.Client(connectionId).SendAsync("DrawOffered");
            }
        }

        public async Task RespondToDraw(bool accepted)
        {
            if (!GetGameByTokenAndToken(out Game game, out string token))
                return;

            if (game.DrawOfferedByUserToken != null)
            {
                if (accepted)
                {
                    await gameManager.EndGame(game, new GameEnded("Draw by agreement", null, GameEndReason.DrawByAgreement));
                }
                else
                {
                    game.DrawOfferedByUserToken = null;
                }
            }

            string? connectionId = game.White.Data.Token == token ? game.Black.ConnectionId : game.White.ConnectionId;
            if (connectionId != null)
            {
                await Clients.Client(connectionId).SendAsync("RemoveDrawPop-up");
            }
        }

        // ═══════════════════════════════════════════
        //           INTERACTION MANAGEMENT
        // ═══════════════════════════════════════════

        public async Task SendMessage(string gameId, string message)
        {
            if (message == "" || message.Length > 100) return;
            if (!GetGameByGameIdAndToken(gameId, out _, out _, out bool owner))
                return;

            await Clients.Group(gameId).SendAsync("ReceiveChatMessage", owner, message);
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