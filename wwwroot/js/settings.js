(function (D) {
    var modal = null;

    function rowCount() {
        return D.el("draftList").children.length;
    }

    function addRow(name) {
        var row = D.el("draftRow").content.cloneNode(true);
        var item = row.querySelector("li");
        var input = item.querySelector("input");
        input.value = name;
        input.maxLength = D.config.maxNameLength;
        item.querySelector(".remove").addEventListener("click", function () {
            item.remove();
            updateHint();
        });
        D.el("draftList").appendChild(item);
    }

    function renderDraft(names) {
        D.el("draftList").innerHTML = "";
        names.forEach(addRow);
        updateHint();
        D.setText("settingsError", "");
    }

    function collectDraft() {
        var inputs = D.el("draftList").querySelectorAll("input");
        return Array.from(inputs).map(function (input) {
            return input.value.trim();
        });
    }

    function updateHint() {
        var count = rowCount();
        D.el("draftHint").textContent = count + " moves";
        D.el("addMove").disabled = count >= D.config.maxMoves;
        D.el("draftList").querySelectorAll(".remove").forEach(function (button) {
            button.disabled = count <= D.config.minMoves;
        });
    }

    function validate(names) {
        if (names.length < D.config.minMoves) {
            return "At least " + D.config.minMoves + " moves are required.";
        }
        if (names.length % 2 === 0) {
            return "The number of moves must be odd.";
        }
        var seen = new Set();
        for (var i = 0; i < names.length; i++) {
            var key = names[i].toLowerCase();
            if (names[i] === "") {
                return "Move names cannot be empty.";
            }
            if (seen.has(key)) {
                return "Move names must be unique: " + names[i];
            }
            seen.add(key);
        }
        return "";
    }

    function addMove() {
        D.postJson("/Game/NewMoveName", { existingNames: collectDraft() }).then(function (data) {
            addRow(data.name);
            updateHint();
        }).catch(function (error) {
            D.setText("settingsError", error.message);
        });
    }

    function save() {
        var names = collectDraft();
        var error = validate(names);
        if (error) {
            D.setText("settingsError", error);
            return;
        }
        D.state.moves = names;
        modal.hide();
        D.game.render();
        D.game.startRound();
    }

    document.addEventListener("DOMContentLoaded", function () {
        modal = new bootstrap.Modal(D.el("settingsModal"));
        new Sortable(D.el("draftList"), { handle: ".grip", animation: 150 });

        D.el("openSettings").addEventListener("click", function () {
            renderDraft(D.state.moves);
            modal.show();
        });
        D.el("addMove").addEventListener("click", addMove);
        D.el("saveMoves").addEventListener("click", save);
        D.el("resetMoves").addEventListener("click", function () {
            renderDraft(D.defaultMoves());
        });
    });
})(window.Duel);
