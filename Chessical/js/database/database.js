const API_URL = "https://205264.leverhet.in/api/Chess.php";

async function Api(status, data = {}) {
    try {
        const res = await fetch(API_URL, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ status, ...data })
        });

        const d = await res.json();

        if (!d.success) {
            alert(d.error);
            return null;
        }

        return d.data;
    } catch (err) {
        alert("FETCH ERROR: " + err.message);
        return null;
    }
}