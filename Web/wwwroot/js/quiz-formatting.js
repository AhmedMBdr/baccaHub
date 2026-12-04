(function () {
    document.querySelectorAll("[data-quiz-content]").forEach(renderQuizContent);
    document.querySelectorAll("#quiz-editor-form").forEach(initializeQuizEditor);
    document.querySelectorAll("#quiz-editor-form").forEach(initializeQuizBuilder);

    function initializeQuizBuilder(form) {
        const list = form.querySelector("#quiz-questions");
        const template = document.querySelector("#quiz-question-template");
        const addQuestion = form.querySelector("#add-question");
        if (!list || !template || !addQuestion) return;

        const reindex = function () {
            [...list.querySelectorAll(".quiz-question")].forEach(function (question, questionIndex) {
                question.querySelector(".question-number").textContent = questionIndex + 1;
                question.querySelectorAll("[name]").forEach(function (input) {
                    input.name = input.name.replace(/Questions\[\d+\]/, `Questions[${questionIndex}]`);
                });
                question.querySelectorAll(".quiz-answer").forEach(function (answer, answerIndex) {
                    answer.querySelector(".answer-number").textContent = answerIndex + 1;
                    answer.querySelectorAll("[name]").forEach(function (input) {
                        input.name = input.name.replace(/Answers\[\d+\]/, `Answers[${answerIndex}]`);
                    });
                    const radio = answer.querySelector('input[type="radio"]');
                    if (radio) radio.value = answerIndex;
                });
            });
        };

        addQuestion.addEventListener("click", function () {
            list.append(template.content.cloneNode(true));
            reindex();
        });

        list.addEventListener("click", function (event) {
            if (!(event.target instanceof Element)) return;
            if (event.target.closest(".remove-question")) {
                event.target.closest(".quiz-question").remove();
            }
            if (event.target.closest(".remove-answer")) {
                event.target.closest(".quiz-answer").remove();
            }
            if (event.target.closest(".add-answer")) {
                const question = event.target.closest(".quiz-question");
                const firstAnswer = question.querySelector(".quiz-answer");
                if (!firstAnswer || question.querySelectorAll(".quiz-answer").length >= 6) return;
                const clone = firstAnswer.cloneNode(true);
                clone.querySelectorAll(".quiz-editor-input").forEach(function (input) { input.value = ""; });
                clone.querySelectorAll('input[type="radio"]').forEach(function (radio) { radio.checked = false; });
                question.querySelector(".quiz-answers").append(clone);
            }
            reindex();
        });

        form.addEventListener("submit", reindex);
    }

    function initializeQuizEditor(form) {
        form.addEventListener("mousedown", function (event) {
            if (event.target instanceof Element && event.target.closest("[data-quiz-format]")) {
                event.preventDefault();
            }
        });

        form.addEventListener("click", function (event) {
            if (!(event.target instanceof Element)) return;
            const button = event.target.closest("[data-quiz-format]");
            if (!button) return;

            const editor = button.closest(".quiz-question, .quiz-answer").querySelector(".quiz-editor-input");
            if (!editor) return;

            const start = editor.selectionStart;
            const end = editor.selectionEnd;
            const selectedText = editor.value.slice(start, end);
            const content = selectedText || (button.dataset.quizFormat === "inline" ? "كود" : "اكتب الكود هنا");
            let formatted;
            let contentStart;

            if (button.dataset.quizFormat === "inline") {
                const marker = "`".repeat(Math.max(1, longestBacktickRun(content) + 1));
                formatted = marker + content + marker;
                contentStart = marker.length;
            } else {
                const languageSelect = button.closest(".quiz-editor-tools").querySelector("[data-quiz-language]");
                const language = languageSelect && /^[a-z\d_+#.-]{1,24}$/i.test(languageSelect.value) ? languageSelect.value : "text";
                const fence = "`".repeat(Math.max(3, longestBacktickRun(content) + 1));
                formatted = fence + language + "\n" + content + "\n" + fence;
                contentStart = fence.length + language.length + 1;
            }

            editor.setRangeText(formatted, start, end, "select");
            editor.focus();
            editor.setSelectionRange(start + contentStart, start + contentStart + content.length);
            editor.dispatchEvent(new Event("input", { bubbles: true }));
        });
    }

    function longestBacktickRun(text) {
        return Math.max(0, ...Array.from(text.matchAll(/`+/g), match => match[0].length));
    }

    function renderQuizContent(container) {
        const lines = container.textContent.replace(/\r\n?/g, "\n").split("\n");
        const fragment = document.createDocumentFragment();
        let plainLines = [];

        function flushPlainLines() {
            if (plainLines.length === 0) return;
            const paragraph = document.createElement("span");
            paragraph.className = "quiz-formatted-text";
            appendInlineText(paragraph, plainLines.join("\n"));
            fragment.appendChild(paragraph);
            plainLines = [];
        }

        for (let index = 0; index < lines.length; index++) {
            const opening = lines[index].match(/^(`{3,})([a-z\d_+#.-]{0,24})\s*$/i);
            if (!opening) {
                plainLines.push(lines[index]);
                continue;
            }

            const closingIndex = lines.indexOf(opening[1], index + 1);
            if (closingIndex < 0) {
                plainLines.push(lines[index]);
                continue;
            }

            flushPlainLines();
            const code = document.createElement("code");
            code.className = "quiz-code-block";
            code.dir = "ltr";
            code.textContent = lines.slice(index + 1, closingIndex).join("\n");
            const language = opening[2];
            if (language) code.dataset.language = language;
            fragment.appendChild(code);
            index = closingIndex;
        }

        flushPlainLines();
        container.replaceChildren(fragment);
    }

    function appendInlineText(container, text) {
        const lines = text.split("\n");
        lines.forEach(function (line, index) {
            if (index > 0) container.appendChild(document.createElement("br"));
            appendInlineLine(container, line);
        });
    }

    function appendInlineLine(container, line) {
        const markers = /(`+)(.+?)\1(?!`)/g;
        let offset = 0;
        let match;

        while ((match = markers.exec(line)) !== null) {
            container.appendChild(document.createTextNode(line.slice(offset, match.index)));
            const code = document.createElement("code");
            code.className = "quiz-inline-code";
            code.dir = "ltr";
            code.textContent = match[2];
            container.appendChild(code);
            offset = markers.lastIndex;
        }

        container.appendChild(document.createTextNode(line.slice(offset)));
    }
})();
