let state = "Login";
const username = document.getElementById("username");
const email = document.getElementById("email");
const password = document.getElementById("password");

async function Login() {
    const data = await Api(state.toLowerCase(), { email: email.value, username: username.value, password: password.value });

    localStorage.setItem("chessData", JSON.stringify(data));

    if (data)
        location.href='home.html';
}

const header = document.getElementById("login-header");
const emailSection = document.getElementById("email-section");
const registerButton = document.getElementById("register-button");
const registerText = document.getElementById("register-text");

function ToggleLoginRegister() {
    state = state === "Login" ? "Register" : "Login";

    header.innerText = state;

    if (state === "Register") {
        emailSection.style.display = "flex";
        registerButton.innerText = "Login";
        registerText.innerText = "Already have an account?";
    }
    else {
        emailSection.style.display = "none";
        registerButton.innerText = "Register";
        registerText.innerText = "Don't have an account?";
    }
}