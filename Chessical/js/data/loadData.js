const data = JSON.parse(localStorage.getItem('chessData'));
const username = data?.username ?? "someone who did not log in!";
let game = null;
let timeWhite = null;
let timeBlack = null;
let token = data?.token;