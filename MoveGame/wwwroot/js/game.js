(function () {
    var MAX_MOVES = 25;
    var MAX_NAME_LENGTH = 24;

    function defaultMoves() {
        return ["Rock", "Paper", "Scissors"];
    }

    var moves = defaultMoves();
    var round = null; // { token, commitment }

    function el(id) {
        return document.getElementById(id);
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
        var half = (n - 1) / 2;
        var distance = (i - j + n) % n;
        return distance >= 1 && distance <= half;
    }

    function showText(id, text) {
        var box = el(id);
        if (text) {
            box.textContent = text;
            box.hidden = false;
        } else {
            box.hidden = true;
        }
    }

    // ---------------------------------------------------------------
    // Main screen
    // ---------------------------------------------------------------

    function renderMoves() {
        var holder = el("moveButtons");
        holder.innerHTML = "";
        for (var i = 0; i < moves.length; i++) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "btn-main";
            button.setAttribute("data-index", String(i));
            button.textContent = moves[i];
            holder.appendChild(button);
        }
        renderRules();
        renderChips();
    }

    function renderRules() {
        var list = el("rulesList");
        list.innerHTML = "";
        var n = moves.length;
        for (var i = 0; i < n; i++) {
            var beaten = [];
            var beatenBy = [];
            for (var j = 0; j < n; j++) {
                if (beats(i, j, n)) {
                    beaten.push(moves[j]);
                }
                if (beats(j, i, n)) {
                    beatenBy.push(moves[j]);
                }
            }

            var line = document.createElement("div");
            line.className = "rule-item";

            var name = document.createElement("strong");
            name.textContent = moves[i];
            line.appendChild(name);
            line.appendChild(document.createTextNode(
                " beats " + beaten.join(", ") + ". Loses to " + beatenBy.join(", ") + "."));
            list.appendChild(line);
        }
    }

    function setButtonsEnabled(enabled) {
        var buttons = el("moveButtons").querySelectorAll("button");
        for (var i = 0; i < buttons.length; i++) {
            buttons[i].disabled = !enabled;
        }
    }

    function startRound() {
        round = null;
        showText("statusLine", "");
        el("resultBox").hidden = true;
        el("fairnessBox").hidden = true;
        el("commitment").textContent = "Sealing...";
        setButtonsEnabled(false);

        return postJson("/Game/Start", { moves: moves }).then(function (data) {
            round = { token: data.token, commitment: data.commitment };
            el("commitment").textContent = data.commitment;
            setButtonsEnabled(true);
        }).catch(function (error) {
            el("commitment").textContent = "-";
            showText("statusLine", error.message + " Reload the page to try again.");
        });
    }

    function play(index) {
        if (!round) {
            return;
        }
        var current = round;
        setButtonsEnabled(false);
        showText("statusLine", "");

        postJson("/Game/Play", {
            token: current.token,
            moves: moves,
            playerMove: moves[index]
        }).then(function (data) {
            round = null;
            showResult(data, current.commitment);
        }).catch(function (error) {
            showText("statusLine", error.message);
            startRound();
        });
    }

    function showResult(data, committedHash) {
        el("playerName").textContent = data.playerMove;
        el("computerName").textContent = data.computerMove;

        var title;
        if (data.outcome === "Win") {
            title = "You win. " + data.playerMove + " beats " + data.computerMove + ".";
        } else if (data.outcome === "Lose") {
            title = "You lose. " + data.computerMove + " beats " + data.playerMove + ".";
        } else {
            title = "Draw. You both chose " + data.playerMove + ".";
        }
        el("outcomeBanner").textContent = title;
        el("resultBox").hidden = false;

        el("fairMessage").textContent = data.message;
        el("fairKey").textContent = data.key;
        el("fairCommitment").textContent = committedHash;
        el("fairRecomputed").textContent = "...";
        el("verifyStatus").textContent = "";
        el("fairnessBox").hidden = false;
        verifyInBrowser(data.key, data.message, committedHash);
    }

    function hexToBytes(hex) {
        var bytes = new Uint8Array(hex.length / 2);
        for (var i = 0; i < bytes.length; i++) {
            bytes[i] = parseInt(hex.substr(i * 2, 2), 16);
        }
        return bytes;
    }

    function bytesToHex(buffer) {
        var bytes = new Uint8Array(buffer);
        var hex = "";
        for (var i = 0; i < bytes.length; i++) {
            hex += ("0" + bytes[i].toString(16)).slice(-2);
        }
        return hex;
    }

    function verifyInBrowser(keyHex, message, committedHash) {
        var status = el("verifyStatus");
        if (!window.crypto || !window.crypto.subtle) {
            el("fairRecomputed").textContent = "Not available in this browser";
            status.textContent = "Your browser cannot calculate HMAC here. Use an external HMAC-SHA256 tool with the values above.";
            return;
        }

        var encoder = new TextEncoder();
        window.crypto.subtle.importKey(
            "raw", hexToBytes(keyHex), { name: "HMAC", hash: "SHA-256" }, false, ["sign"]
        ).then(function (key) {
            return window.crypto.subtle.sign("HMAC", key, encoder.encode(message));
        }).then(function (signature) {
            var hex = bytesToHex(signature);
            el("fairRecomputed").textContent = hex;
            if (hex === committedHash) {
                status.textContent = "The codes match. The computer's move was fixed before you chose.";
            } else {
                status.textContent = "The codes do not match.";
            }
        }).catch(function () {
            status.textContent = "Could not verify in the browser.";
        });
    }

    // ---------------------------------------------------------------
    // Moves settings
    // ---------------------------------------------------------------

    function addDraftItem(name) {
        var item = document.createElement("li");
        item.className = "draft-item";

        var handle = document.createElement("span");
        handle.className = "drag-handle";
        handle.textContent = "Drag";
        handle.title = "Drag to reorder";

        var input = document.createElement("input");
        input.type = "text";
        input.className = "form-control form-control-sm";
        input.maxLength = MAX_NAME_LENGTH;
        input.value = name;
        input.setAttribute("aria-label", "Move name");

        var remove = document.createElement("button");
        remove.type = "button";
        remove.className = "remove-btn";
        remove.textContent = "Remove";
        remove.addEventListener("click", function () {
            item.parentNode.removeChild(item);
            updateDraftHint();
        });

        item.appendChild(handle);
        item.appendChild(input);
        item.appendChild(remove);
        el("draftList").appendChild(item);
    }

    function renderDraft(list) {
        el("draftList").innerHTML = "";
        for (var i = 0; i < list.length; i++) {
            addDraftItem(list[i]);
        }
        updateDraftHint();
        showText("settingsError", "");
    }

    function collectDraft() {
        var result = [];
        var inputs = el("draftList").querySelectorAll("input");
        for (var i = 0; i < inputs.length; i++) {
            result.push(inputs[i].value.trim());
        }
        return result;
    }

    function updateDraftHint() {
        var count = el("draftList").querySelectorAll(".draft-item").length;
        var text = count + " moves";
        if (count < 3) {
            text += ", need at least 3";
        } else if (count % 2 === 0) {
            text += ", need an odd number";
        }
        el("draftHint").textContent = text;
        el("addMove").disabled = count >= MAX_MOVES;

        var removeButtons = el("draftList").querySelectorAll(".remove-btn");
        for (var i = 0; i < removeButtons.length; i++) {
            removeButtons[i].disabled = count <= 3;
        }
    }

    function validateDraft(list) {
        if (list.length < 3) {
            return "At least 3 moves are required.";
        }
        if (list.length % 2 === 0) {
            return "The number of moves must be odd. Add or remove one move.";
        }
        for (var i = 0; i < list.length; i++) {
            if (list[i] === "") {
                return "Move names cannot be empty.";
            }
            for (var j = 0; j < i; j++) {
                if (list[j].toLowerCase() === list[i].toLowerCase()) {
                    return "Move names must be unique: \"" + list[i] + "\" is used twice.";
                }
            }
        }
        return "";
    }

    function addMove() {
        el("addMove").disabled = true;
        postJson("/Game/NewMoveName", { existingNames: collectDraft() }).then(function (data) {
            addDraftItem(data.name);
            updateDraftHint();
        }).catch(function (error) {
            showText("settingsError", error.message);
            updateDraftHint();
        });
    }

    function saveMoves() {
        var draft = collectDraft();
        var error = validateDraft(draft);
        if (error) {
            showText("settingsError", error);
            return;
        }
        moves = draft;
        bootstrap.Modal.getInstance(el("settingsModal")).hide();
        renderMoves();
        startRound();
    }

    // ---------------------------------------------------------------
    // Help bot
    // ---------------------------------------------------------------

    function addBubble(kind, text, source) {
        var bubble = document.createElement("div");
        bubble.className = "bubble " + kind;
        bubble.textContent = text;
        if (source) {
            var label = document.createElement("span");
            label.className = "bubble-source";
            label.textContent = source === "ai" ? "AI answer" : "Built-in answer";
            bubble.appendChild(label);
        }
        var log = el("chatLog");
        log.appendChild(bubble);
        log.scrollTop = log.scrollHeight;
        return bubble;
    }

    function renderChips() {
        var row = el("chipRow");
        row.innerHTML = "";
        var questions = [
            "What move wins against " + moves[0] + "?",
            "Does " + moves[1] + " beat " + moves[0] + "?",
            "What is the best possible strategy?",
            "How can I verify fairness?"
        ];
        for (var i = 0; i < questions.length; i++) {
            var chip = document.createElement("button");
            chip.type = "button";
            chip.className = "chip";
            chip.textContent = questions[i];
            chip.setAttribute("data-question", questions[i]);
            row.appendChild(chip);
        }
    }

    function ask(question) {
        question = question.trim();
        if (!question) {
            return;
        }
        addBubble("user", question, "");
        var waiting = addBubble("bot", "...", "");

        postJson("/Help/Ask", { question: question, moves: moves }).then(function (data) {
            waiting.parentNode.removeChild(waiting);
            addBubble("bot", data.answer, data.source);
        }).catch(function (error) {
            waiting.parentNode.removeChild(waiting);
            addBubble("bot", "Sorry, I could not answer: " + error.message, "");
        });
    }

    // ---------------------------------------------------------------
    // Wiring
    // ---------------------------------------------------------------

    function init() {
        renderMoves();

        el("moveButtons").addEventListener("click", function (event) {
            var button = event.target.closest("button");
            if (button && !button.disabled) {
                play(parseInt(button.getAttribute("data-index"), 10));
            }
        });

        el("nextRound").addEventListener("click", startRound);

        var settingsModal = new bootstrap.Modal(el("settingsModal"));
        el("openSettings").addEventListener("click", function () {
            renderDraft(moves);
            settingsModal.show();
        });
        el("addMove").addEventListener("click", addMove);
        el("saveMoves").addEventListener("click", saveMoves);
        el("resetMoves").addEventListener("click", function () {
            renderDraft(defaultMoves());
        });
        new Sortable(el("draftList"), { handle: ".drag-handle", animation: 150 });

        var helpPanel = new bootstrap.Offcanvas(el("helpPanel"));
        var greeted = false;
        el("openHelp").addEventListener("click", function () {
            helpPanel.show();
            if (!greeted) {
                greeted = true;
                addBubble("bot", "Hi. Ask me anything about the rules of your current moves.", "");
            }
        });

        el("chatForm").addEventListener("submit", function (event) {
            event.preventDefault();
            var input = el("chatInput");
            var text = input.value;
            input.value = "";
            ask(text);
        });

        el("chipRow").addEventListener("click", function (event) {
            var chip = event.target.closest("button");
            if (chip) {
                ask(chip.getAttribute("data-question"));
            }
        });

        startRound();
    }

    document.addEventListener("DOMContentLoaded", init);
})();
