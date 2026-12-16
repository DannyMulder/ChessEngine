let connection = null;
let connected = false;

// const url = `https://205264.app.leverhet.in/ChessHub?token=${token}`;
const url = `http://localhost:5000/ChessHub?token=`;

async function Connect() {
    connection = new signalR.HubConnectionBuilder()
        .withUrl(url + token) // Remove + token when online
        .build();

    try {
        connection.on("ReceiveMessage", message => {
            ShowNotification("Server message", message);
        });

        connection.on("ReceiveGame", gameData => {
            board = BoardHelper(false, gameData.board);
            white = gameData.isWhite;
            whiteToMove = gameData.clock.whiteToMove;
            lastMove = gameData.lastMove;
            whiteTime = Number(gameData.clock.whiteTime);
            blackTime = Number(gameData.clock.blackTime);

            ShowPlayerInformation(gameData);
            CreateBoard(gameData.isWhite);
            GetLegalMoves(gameData.isWhite);
        });

        connection.on("GameEnded", message => {
            ShowNotification("Game ended", message);
        });

        connection.on("DrawOffered", _ => {
            ShowDrawOffer();
        })

        connection.on("RemoveDrawPop-up", _ => {
            document.getElementById("draw-offer-container").replaceChildren();
        })

        await connection.start();
        connected = true;
        console.log("Connected to ChessHub!");

        await connection.invoke("Rejoin");
    }
    catch (error) {
        console.error("Connection failed:", error);
    }
}

async function SendMove(start, end, type) {
    try {
        await connection.invoke("SendMove", {Start: start, End: end, Piece: type});
    }
    catch (error) {
        console.error("Sending move failed:", error);
    }
}