let busy = false;
let connected = false;

async function Queue(button) {
    if (busy || !connected) return;
    busy = true;
    try {
        let inQueue = await connection.invoke("Queue", token);
        if (inQueue) {
            button.innerText = `Waiting in Queue...`
        }
        else {
            button.innerText = 'Play';
        }
    }
    finally {
        busy = false;
    }
}

function SwitchSection(id) {
    document.querySelectorAll(`section`).forEach(section => section.style.display = 'none');
    document.getElementById(id).style.display = 'flex';
}

document.getElementById("name-display").innerText = "Welcome " + username;








let connection = null;

// const url = `https://205264.app.leverhet.in/ChessHub?token=${token}`;
const url = `http://localhost:5000/ChessHub?token=${token}`;

async function Connect() {
    connection = new signalR.HubConnectionBuilder()
        .withUrl(url)
        .build();

    try {
        connection.on("ReceiveMessage", message => {
            console.log(message);
        })

        connection.on("GameStarted", gameId => {
            location.href = 'online.html?gameId=' + gameId;
        });

        connection.onclose(error => {
            console.log("Connection closed:", error);
        });

        await connection.start();
        connected = true;
        console.log("Connected to ChessHub!");
    }
    catch (error) {
        console.error("Connection failed:", error);
    }
}

Connect();