// Shared state and helpers. Limits come from the server (data attributes on #app).
window.Duel = (function () {
    var root = document.getElementById("app");
    var DEFAULT_MOVES = ["Rock", "Paper", "Scissors"];

    var config = {
        minMoves: parseInt(root.dataset.minMoves, 10),
        maxMoves: parseInt(root.dataset.maxMoves, 10),
        maxNameLength: parseInt(root.dataset.maxNameLength, 10)
    };

    var state = { moves: DEFAULT_MOVES.slice() };

    function el(id) {
        return document.getElementById(id);
    }

    function defaultMoves() {
        return DEFAULT_MOVES.slice();
    }

    function postJson(url, body) {
        return fetch(url, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(body)
        }).then(function (response) {
            return response.json().then(function (data) {
                if (!response.ok) {
                    throw new Error(data.error || "Something went wrong.");
                }
                return data;
            });
        });
    }

    // Same rule as on the server: a move beats the (n - 1) / 2 moves right before it.
    function beats(i, j, n) {
        var distance = (i - j + n) % n;
        return distance >= 1 && distance <= (n - 1) / 2;
    }

    function setText(id, text) {
        var node = el(id);
        node.textContent = text;
        node.hidden = !text;
    }

    return {
        config: config,
        state: state,
        el: el,
        defaultMoves: defaultMoves,
        postJson: postJson,
        beats: beats,
        setText: setText
    };
})();
