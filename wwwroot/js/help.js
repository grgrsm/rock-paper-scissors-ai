(function (D) {
    function addBubble(kind, text) {
        var bubble = document.createElement("div");
        bubble.className = "bubble " + kind;
        bubble.textContent = text;
        var log = D.el("chatLog");
        log.appendChild(bubble);
        log.scrollTop = log.scrollHeight;
        return bubble;
    }

    function ask(question) {
        addBubble("user", question);
        var waiting = addBubble("bot", "...");

        D.postJson("/Help/Ask", { question: question, moves: D.state.moves }).then(function (data) {
            waiting.textContent = data.answer;
        }).catch(function (error) {
            waiting.textContent = error.message;
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        var panel = new bootstrap.Offcanvas(D.el("helpPanel"));
        D.el("openHelp").addEventListener("click", function () {
            panel.show();
        });

        D.el("chatForm").addEventListener("submit", function (event) {
            event.preventDefault();
            var input = D.el("chatInput");
            var question = input.value.trim();
            input.value = "";
            if (question) {
                ask(question);
            }
        });
    });
})(window.Duel);
