async function SendMove(start, end, type) {
    busy = true;

    try {
        const newBoard = await Api("UpdateBoard", {
            Board: BoardHelper(true, board), Move: {Start: start, End: end, Piece: type},
        })

        const data = await Api("EngineMove", {
            White: false, Board: BoardHelper(true, newBoard), Depth: 5, ThinkTime: 3
        });

        board = BoardHelper(false, data.newBoard);

        CreateBoard(white);
        await GetLegalMoves(true);

    } catch (error) {
        console.error("SendMove failed:", error);
    } finally {
        busy = false;
    }
}