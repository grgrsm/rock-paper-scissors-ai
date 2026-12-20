(function (D) {
    var round = null; // { token, sealed }

    // ---- rendering ----

    function renderMoveButtons() {
        var holder = D.el("moveButtons");
        holder.innerHTML = "";
        D.state.moves.forEach(function (name, index) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "btn-main";
            button.dataset.index = index;
            button.textContent = name;
            holder.appendChild(button);
        });
    }

    function renderRules() {
        var moves = D.state.moves;
        var list = D.el("rulesList");
        list.innerHTML = "";
        moves.forEach(function (name, i) {
            var beaten = moves.filter(function (other, j) {
                return D.beats(i, j, moves.length);
            });
            var item = document.createElement("li");
            item.textContent = name + " beats " + beaten.join(", ");
            list.appendChild(item);
        });
    }

    function render() {
        renderMoveButtons();
        renderRules();
    }

    function setButtonsEnabled(enabled) {
        D.el("moveButtons").querySelectorAll("button").forEach(function (button) {
            button.disabled = !enabled;
        });
    }

    function setRevealVisible(visible) {
        document.querySelectorAll(".reveal").forEach(function (row) {
            row.hidden = !visible;
        });
    }

    // ---- round flow ----

    function startRound() {
        round = null;
        D.setText("status", "");
        D.setText("result", "");
        setRevealVisible(false);
        D.el("sealed").textContent = "...";
        setButtonsEnabled(false);

        return D.postJson("/Game/Start", { moves: D.state.moves }).then(function (data) {
            round = { token: data.token, sealed: data.commitment };
            D.el("sealed").textContent = data.commitment;
            setButtonsEnabled(true);
        }).catch(function (error) {
            D.el("sealed").textContent = "-";
            D.setText("status", error.message);
        });
    }

    function play(index) {
        if (!round) {
            return;
        }
        var current = round;
        setButtonsEnabled(false);
        D.setText("status", "");

        D.postJson("/Game/Play", {
            token: current.token,
            moves: D.state.moves,
            playerMove: D.state.moves[index]
        }).then(function (data) {
            round = null;
            showOutcome(data);
            showReveal(data, current.sealed);
        }).catch(function (error) {
            D.setText("status", error.message);
            startRound();
        });
    }

    function outcomeText(data) {
        if (data.outcome === "Win") {
            return "You win. " + data.playerMove + " beats " + data.computerMove + ".";
        }
        if (data.outcome === "Lose") {
            return "You lose. " + data.computerMove + " beats " + data.playerMove + ".";
        }
        return "Draw. You both chose " + data.playerMove + ".";
    }

    function showOutcome(data) {
        D.setText("result", outcomeText(data));
    }

    // ---- verification ----

    function showReveal(data, sealed) {
        D.el("revealMove").textContent = data.computerMove;
        D.el("revealKey").textContent = data.key;
        D.el("revealHash").textContent = "...";
        D.el("revealCheck").textContent = "";
        setRevealVisible(true);

        if (!window.crypto || !window.crypto.subtle) {
            D.el("revealCheck").textContent = "Cannot verify in this browser";
            return;
        }

        hmacHex(data.key, data.computerMove).then(function (hex) {
            D.el("revealHash").textContent = hex;
            D.el("revealCheck").textContent = hex === sealed ? "Match" : "No match";
        }).catch(function () {
            D.el("revealCheck").textContent = "Cannot verify in this browser";
        });
    }

    function hmacHex(keyHex, message) {
        var keyBytes = keyHex.match(/../g).map(function (pair) {
            return parseInt(pair, 16);
        });
        return crypto.subtle.importKey(
            "raw", new Uint8Array(keyBytes), { name: "HMAC", hash: "SHA-256" }, false, ["sign"]
        ).then(function (key) {
            return crypto.subtle.sign("HMAC", key, new TextEncoder().encode(message));
        }).then(function (signature) {
            return Array.from(new Uint8Array(signature)).map(function (byte) {
                return byte.toString(16).padStart(2, "0");
            }).join("");
        });
    }

    // ---- wiring ----

    document.addEventListener("DOMContentLoaded", function () {
        render();

        D.el("moveButtons").addEventListener("click", function (event) {
            var button = event.target.closest("button");
            if (button && !button.disabled) {
                play(parseInt(button.dataset.index, 10));
            }
        });
        D.el("nextRound").addEventListener("click", startRound);

        startRound();
    });

    D.game = { render: render, startRound: startRound };
})(window.Duel);
