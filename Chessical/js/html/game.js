const boardInterface = document.getElementById("board");

let board = {
    whitePawns: 0x00FF000000000000n,
    whiteKnights: 0x4200000000000000n,
    whiteBishops: 0x2400000000000000n,
    whiteRooks: 0x8100000000000000n,
    whiteQueens: 0x0800000000000000n,
    whiteKing: 0x1000000000000000n,

    blackPawns: 0x000000000000FF00n,
    blackKnights: 0x0000000000000042n,
    blackBishops: 0x0000000000000024n,
    blackRooks: 0x0000000000000081n,
    blackQueens: 0x0000000000000008n,
    blackKing: 0x0000000000000010n
}

let busy = false;
let white = true;
let whiteToMove = true;

let piecesOnBoard = [];
let piecesMoves = [];
let lastMove = null;
let pieceSelected = null;

function GetPieceAt(board, index) {
    const mask = 1n << BigInt(index);

    for (const [name, bitboard] of Object.entries(board)) {
        if ((bitboard & mask) !== 0n) return name;
    }

    return null;
}

function CreateBoard(color) {
    boardInterface.innerHTML = "";
    piecesOnBoard.forEach(piece => piece.remove());
    piecesOnBoard = [];

    for (let i = color ? 0 : 63; color ? i < 64 : i > -1; color ? i++ : i--) {
        const square = document.createElement("div");
        square.classList.add("square", "placeable");
        square.id = "square_" + i;
        OnSquareClicked(square);

        const row = Math.floor(i / 8);
        const col = i % 8;

        if ((row + col) % 2 === 0) square.style.backgroundColor = getComputedStyle(document.body).getPropertyValue("--accent"); else square.style.backgroundColor = getComputedStyle(document.body).getPropertyValue("--layer");

        boardInterface.appendChild(square);

        const piece = GetPieceAt(board, i);

        if (piece !== null) SpawnPiece(i, square.getBoundingClientRect(), piece);
    }

    ShowLastMove();
}

CreateBoard(true);

function SpawnPiece(i, bounds, pieceName) {
    const piece = document.createElement("div");
    piece.classList.add("draggablePiece", "placeable");

    piece.style.top = bounds.top + "px";
    piece.style.left = bounds.left + "px";
    piece.style.width = bounds.width + "px";
    piece.style.height = bounds.height + "px";

    const white = pieceName.startsWith("white");
    const type = pieceName.replace(white ? "white" : "black", "");

    const symbol = {
        Pawns: "p", Knights: "n", Bishops: "b", Rooks: "r", Queens: "q", King: "k"
    }[type];

    const pieceIndex = {
        p: 0, n: 1, b: 2, r: 3, q: 4, k: 5
    }[symbol];

    piece.style.backgroundImage = `url(../../Chessical/images/pieces/${white ? "w" : "b"}${symbol}.png)`;

    piece.id = i;
    piece.dataset.color = white ? "white" : "black";
    piece.dataset.type = pieceIndex + (white ? 0 : 6);

    // allPieces.set(i, new Piece(piece, symbol));

    // OnDrag(piece);
    OnPieceClicked(piece);

    piecesOnBoard.push(piece);
    document.body.appendChild(piece);
}

function ClearVisuals() {
    for (let i = 0; i < 64; i++) {
        const square = document.getElementById("square_" + i.toString());

        const row = Math.floor(i / 8);
        const col = i % 8;

        if ((row + col) % 2 === 0) square.style.backgroundColor = getComputedStyle(document.body).getPropertyValue("--accent"); else square.style.backgroundColor = getComputedStyle(document.body).getPropertyValue("--layer");
        ;
    }

    ShowLastMove();
}

window.addEventListener("resize", () => CreateBoard(white));

let originBounds = null;
let draggingPiece = null;
let dragging = false;

function OnPieceClicked(piece) {
    piece.onclick = async () => {
        if (busy) return;

        if (!pieceSelected) {
            if (piece.dataset.color === (white ? "white" : "black")) {
                ShowMoves(piece);
                pieceSelected = piece;
            }
            return;
        }

        if (piece === pieceSelected) {
            ClearVisuals();
            pieceSelected = null;
            return;
        }

        if (piece.dataset.color === pieceSelected.dataset.color) {
            ShowMoves(piece);
            pieceSelected = piece;
            return;
        }

        TryMove(piece);
    };
}

function OnSquareClicked(square) {
    square.onclick = async () => {
        if (!pieceSelected || busy) return;

        await TryMove(square);
    };
}

async function TryMove(target) {
    if (!pieceSelected || busy) return;
    busy = true;

    if (pieceSelected.dataset.color !== (white ? "white" : "black")) {
        busy = false;
        return;
    }
    ;

    const pieceId = pieceSelected.id;
    const pieceType = pieceSelected.dataset.type;
    const toGo = target.id.split("_").pop();

    const validMove = piecesMoves.find(move => move.start.toString() === pieceId && move.end.toString() === toGo && move.piece.toString() === pieceType);

    if (!validMove) {
        busy = false;
        return;
    };

    const selected = pieceSelected;

    BoundsHelper(selected, target.getBoundingClientRect());
    ClearVisuals();

    if (target !== selected && target.dataset.color) {
        target.remove();
    };

    selected.id = toGo;
    pieceSelected = null;

    try {
        await SendMove(Number(pieceId), Number(toGo), Number(pieceType), false);
        await GetLegalMoves(white);
    } finally {
        busy = false;
    };
};

function BoundsHelper(element, bounds) {
    element.style.left = bounds.left + "px";
    element.style.top = bounds.top + "px";
};


function ShowMoves(piece) {
    ClearVisuals();
    const moves = piecesMoves.filter(move => move.start == piece.id);
    if (moves.length > 0) {
        for (const move of moves) {
            document.getElementById("square_" + move.end).style.backgroundColor = getComputedStyle(document.body).getPropertyValue("--highlight");
        };
    };
};

function ShowLastMove() {
    if (lastMove === null || lastMove.start === lastMove.end) return;

    const start = document.getElementById("square_" + lastMove.start);
    start.style.backgroundColor = "#FF5D8F";

    const end = document.getElementById("square_" + lastMove.end);
    end.style.backgroundColor = "#FF5D8F";
}

document.addEventListener("contextmenu", (e) => {
    e.preventDefault();
    pieceSelected = null;
    ClearVisuals();
})

async function GetLegalMoves(white) {
    try {
        const data = await Api("LegalMoves", {
            White: white,
            Board: Object.fromEntries(Object.entries(board).map(([key, value]) => [key, value.toString()]))
        });

        piecesMoves = data;

    } catch (e) {
        console.error(e);
    }
}


function BoardHelper(toSend, newBoard) {
    if (toSend) {
        return Object.fromEntries(Object.entries(newBoard).map(([key, value]) => [key, value.toString()]));
    } else {
        return Object.fromEntries(Object.entries(newBoard).map(([key, value]) => [key, BigInt(value)]));
    }
}

async function Api(method, dataToSend) {
    // let url = `https://205264.app.leverhet.in/${method}`;
    let url = `http://localhost:5000/${method}`;

    const response = await fetch(url, {
        method: "POST", headers: {
            "Content-Type": "application/json"
        }, body: JSON.stringify(dataToSend)
    });

    const responseText = await response.text();

    if (!response.ok) throw new Error(`HTTP ${response.status}: ${responseText}`);

    if (!responseText) return null;

    return JSON.parse(responseText);
}