function ShowNotification(title, message) {
    const container = document.getElementById("notification-container");

    const notification = document.createElement("div");
    notification.className = "notification";

    const heading = document.createElement("strong");
    heading.textContent = title;

    const description = document.createElement("p");
    description.textContent = message;

    notification.append(heading, description);

    container.prepend(notification);

    setTimeout(() => {
        notification.classList.add("removing");

        notification.addEventListener("animationend", () => {
            notification.remove();
        }, { once: true });
    }, 5000);
}

function ShowDrawOffer() {
    const container = document.getElementById("draw-offer-container");

    container.replaceChildren();

    const notification = document.createElement("div");
    notification.className = "draw-offer";

    const title = document.createElement("strong");
    title.textContent = "Draw offer";

    const description = document.createElement("p");
    description.textContent = "Your opponent has offered a draw.";

    const buttons = document.createElement("div");
    buttons.className = "draw-offer-buttons";

    const accept = document.createElement("button");
    accept.textContent = "Accept";

    const reject = document.createElement("button");
    reject.textContent = "Reject";

    accept.onclick = () => {
        container.replaceChildren();
        connection.invoke("RespondToDraw", true)
    };

    reject.onclick = () => {
        container.replaceChildren();
        connection.invoke("RespondToDraw", false)
    };

    buttons.append(accept, reject);
    notification.append(title, description, buttons);
    container.append(notification);
}

function ShowDrawPending() {
    const container = document.getElementById("draw-offer-container");

    container.replaceChildren();

    const notification = document.createElement("div");
    notification.className = "draw-offer";

    const title = document.createElement("strong");
    title.textContent = "Draw offer";

    const description = document.createElement("p");
    description.textContent = "Pending...";

    notification.append(title, description);
    container.append(notification);
}

function FormatTime(seconds) {
    const minutes = Math.floor(seconds / 60);
    const remainingSeconds = Math.floor(seconds % 60);

    return `${String(minutes).padStart(2, "0")}:${String(remainingSeconds).padStart(2, "0")}`;
}

function ShowPlayerInformation(gameData) {
    if (white) {
        document.getElementById("opponent-name").textContent = "working on it"; // gameData.black.username
        document.getElementById("you-name").textContent = "working on it"; // gameData.white.username
    }
    else {
        document.getElementById("opponent-name").textContent = "working on it";
        document.getElementById("you-name").textContent = "working on it";
    }
}

let whiteTime = -1;
let blackTime = -1;

function UpdateClock() {
    if (whiteTime <= 0 || blackTime <= 0) return;

    if (whiteToMove) {
        whiteTime = Math.max(0, whiteTime - 1);
    } else {
        blackTime = Math.max(0, blackTime - 1);
    }

    if (white) {
        const opponent = document.getElementById("opponent-clock")
        opponent.textContent = FormatTime(blackTime);
        const you = document.getElementById("you-clock")
        you.textContent = FormatTime(whiteTime);
    }
    else {
        const opponent = document.getElementById("opponent-clock")
        opponent.textContent = FormatTime(whiteTime);
        const you = document.getElementById("you-clock")
        you.textContent = FormatTime(blackTime);
    }
}

setInterval(UpdateClock, 1000);