(function () {
    document.querySelectorAll("[data-rich-lesson-editor]").forEach(initializeEditor);
    document.addEventListener("click", handleCodeCopy);
    highlightCodeBlocks(document);

    function initializeEditor(container) {
        const surface = container.querySelector(".lesson-editor-surface");
        const source = container.querySelector(".lesson-editor-source");
        const toolbar = container.querySelector(".lesson-editor-toolbar");
        const tablePicker = container.querySelector("[data-table-picker]");
        const tableTools = container.querySelector("[data-table-tools]");
        const preview = container.querySelector("[data-editor-preview]");
        const previewContent = preview && preview.querySelector(".lesson-editor-preview-content");
        const form = source && source.form;

        if (!surface || !source || !toolbar || !tablePicker || !tableTools || !form) return;

        surface.hidden = false;
        toolbar.hidden = false;
        source.hidden = true;

        let savedRange = null;

        document.addEventListener("selectionchange", function () {
            saveSelection();
            updateTableTools();
        });
        surface.addEventListener("mouseup", updateTableTools);
        surface.addEventListener("keyup", updateTableTools);
        surface.addEventListener("input", function () {
            updateTableTools();
            if (preview && !preview.hidden) renderPreview();
        });

        container.addEventListener("mousedown", function (event) {
            if (!(event.target instanceof Element)) return;
            if (event.target.closest("button")) event.preventDefault();
            if (event.target.matches('[data-editor-action="text-color"], [data-editor-action="heading-color"], [data-editor-action="link-color"]')) saveSelection();
        });

        container.addEventListener("click", function (event) {
            if (!(event.target instanceof Element)) return;
            const button = event.target.closest("button[data-editor-action]");
            if (!button) return;

            const action = button.dataset.editorAction;
            if (action === "table-toggle") {
                tablePicker.hidden = !tablePicker.hidden;
                tableTools.hidden = true;
                return;
            }
            if (action === "table-cancel") {
                tablePicker.hidden = true;
                return;
            }
            if (action === "table-insert") {
                insertTable();
                return;
            }
            if (action === "preview-toggle") {
                togglePreview(button);
                return;
            }
            if (action === "link") {
                insertLink();
                return;
            }
            if (action === "inline-code") {
                insertInlineCode();
                return;
            }
            if (action === "code-block") {
                insertCodeBlock();
                return;
            }
            if (action === "row-above" || action === "row-below") {
                addTableRow(action === "row-above");
                return;
            }
            if (action === "row-remove") {
                removeTableRow();
                return;
            }
            if (action === "column-before" || action === "column-after") {
                addTableColumn(action === "column-before");
                return;
            }
            if (action === "column-remove") {
                removeTableColumn();
                return;
            }
            if (action === "header-toggle") {
                toggleTableHeader();
                return;
            }
            if (action === "table-remove") {
                removeSelectedTable();
                return;
            }

            runCommand(action);
        });

        container.addEventListener("change", function (event) {
            const control = event.target;
            if (!(control instanceof HTMLInputElement || control instanceof HTMLSelectElement)) return;

            if (control.matches('[data-editor-action="text-color"]')) {
                applyTextColor(control.value);
            } else if (control.matches('[data-editor-action="heading-color"]')) {
                applyHeadingColor(control.value);
            } else if (control.matches('[data-editor-action="link-color"]')) {
                applyLinkColor(control.value);
            } else if (control.matches('[data-editor-action="block"]')) {
                runCommand("formatBlock", "<" + control.value + ">");
            }
        });

        surface.addEventListener("paste", function (event) {
            const text = event.clipboardData && event.clipboardData.getData("text/plain");
            if (text === null || text === undefined) return;
            event.preventDefault();
            document.execCommand("insertText", false, text);
        });

        form.addEventListener("submit", function () {
            const documentContent = serializeDocument(surface);
            const hasContent = documentContent.blocks.some(block => {
                if (block.type === "code") return Boolean(block.code.trim());
                if (block.type === "table") return block.rows.some(row => row.cells.some(cell => cell.runs.some(run => run.text.trim())));
                if (block.items) return block.items.some(item => item.runs.some(run => run.text.trim()));
                return block.runs && block.runs.some(run => run.text.trim());
            });
            source.value = hasContent ? JSON.stringify(documentContent) : "";
        });

        function saveSelection() {
            const selection = window.getSelection();
            if (selection && selection.rangeCount > 0 && surface.contains(selection.getRangeAt(0).commonAncestorContainer)) {
                savedRange = selection.getRangeAt(0).cloneRange();
            }
        }

        function restoreSelection() {
            if (!savedRange || !surface.contains(savedRange.commonAncestorContainer)) return false;
            const selection = window.getSelection();
            selection.removeAllRanges();
            selection.addRange(savedRange);
            return true;
        }

        function currentSelection() {
            restoreSelection();
            const selection = window.getSelection();
            return selection && selection.rangeCount > 0 && surface.contains(selection.getRangeAt(0).commonAncestorContainer)
                ? selection
                : null;
        }

        function runCommand(command, value) {
            surface.focus();
            restoreSelection();
            document.execCommand(command, false, value);
            saveSelection();
            updateTableTools();
        }

        function applyTextColor(color) {
            if (!/^#[0-9a-f]{6}$/i.test(color)) return;
            const selection = currentSelection();
            if (!selection) {
                setEditorStatus(container, "حدّد نصًا أو ضع المؤشر في موضع الكتابة لتغيير لون النص.");
                return;
            }

            runCommand("foreColor", color);
            setEditorStatus(container, "تم تطبيق لون النص المحدد.");
        }

        function applyHeadingColor(color) {
            if (!/^#[0-9a-f]{6}$/i.test(color)) return;
            const selection = currentSelection();
            let node = selection && selection.anchorNode;
            if (node && node.nodeType === Node.TEXT_NODE) node = node.parentElement;
            const heading = node && node.closest ? node.closest("h1, h2, h3, h4") : null;
            if (!heading || !surface.contains(heading)) {
                setEditorStatus(container, "ضع المؤشر داخل عنوان لتغيير لون العنوان.");
                return;
            }

            heading.style.color = color;
            surface.focus();
            restoreSelection();
            setEditorStatus(container, "تم تغيير لون العنوان.");
        }

        function applyLinkColor(color) {
            if (!/^#[0-9a-f]{6}$/i.test(color)) return;
            const selection = currentSelection();
            let node = selection && selection.anchorNode;
            if (node && node.nodeType === Node.TEXT_NODE) node = node.parentElement;
            const link = node && node.closest ? node.closest("a") : null;
            if (!link || !surface.contains(link)) {
                setEditorStatus(container, "ضع المؤشر داخل الرابط لتغيير لونه.");
                return;
            }

            link.style.color = color;
            surface.focus();
            restoreSelection();
            setEditorStatus(container, "تم تغيير لون الرابط.");
        }

        function selectedCell() {
            const range = contextRange();
            let node = range && range.startContainer;
            if (node && node.nodeType === Node.TEXT_NODE) node = node.parentElement;
            const cell = node && node.closest ? node.closest("td, th") : null;
            return cell && surface.contains(cell) ? cell : null;
        }

        function contextRange() {
            const selection = window.getSelection();
            if (selection && selection.rangeCount > 0 && surface.contains(selection.getRangeAt(0).commonAncestorContainer)) {
                return selection.getRangeAt(0);
            }
            return savedRange && surface.contains(savedRange.commonAncestorContainer) ? savedRange : null;
        }

        function updateTableTools() {
            if (!surface.contains(document.activeElement) && !container.contains(document.activeElement)) {
                tableTools.hidden = true;
                return;
            }

            const cell = selectedCell();
            const table = cell && cell.closest("table");
            if (!table || !surface.contains(table)) {
                tableTools.hidden = true;
                return;
            }

            tableTools.hidden = false;
            const description = tableTools.querySelector("[data-table-description]");
            description.textContent = "جدول: " + table.rows.length + " صفوف × " + (table.rows[0] ? table.rows[0].cells.length : 0) + " أعمدة";
        }

        function insertTable() {
            const rowInput = tablePicker.querySelector("[data-table-rows]");
            const columnInput = tablePicker.querySelector("[data-table-columns]");
            const headerInput = tablePicker.querySelector("[data-table-header]");
            const rowCount = Number.parseInt(rowInput.value, 10);
            const columnCount = Number.parseInt(columnInput.value, 10);
            if (!Number.isInteger(rowCount) || rowCount < 1 || rowCount > 30 || !Number.isInteger(columnCount) || columnCount < 1 || columnCount > 12) {
                setEditorStatus(container, "اختر من 1 إلى 30 صفًا ومن 1 إلى 12 عمودًا.");
                return;
            }

            const table = document.createElement("table");
            let remainingRows = rowCount;
            if (headerInput.checked) {
                const head = table.createTHead();
                head.appendChild(createTableRow(columnCount, "th"));
                remainingRows--;
            }

            if (remainingRows > 0) {
                const body = table.createTBody();
                for (let index = 0; index < remainingRows; index++) {
                    body.appendChild(createTableRow(columnCount, "td"));
                }
            }

            insertBlockNode(table);
            tablePicker.hidden = true;
            const firstCell = table.rows[0] && table.rows[0].cells[0];
            if (firstCell) focusCell(firstCell);
            setEditorStatus(container, "أُدرج الجدول. استخدم أدوات الجدول لإضافة أو حذف الصفوف والأعمدة.");
        }

        function createTableRow(columnCount, cellTag) {
            const row = document.createElement("tr");
            for (let index = 0; index < columnCount; index++) {
                const cell = document.createElement(cellTag);
                cell.appendChild(document.createElement("br"));
                row.appendChild(cell);
            }
            return row;
        }

        function addTableRow(before) {
            const cell = selectedCell();
            if (!cell) return;
            const row = cell.parentElement;
            const table = row.closest("table");
            if (table.rows.length >= 200) {
                setEditorStatus(container, "وصل الجدول إلى الحد الأقصى وهو 200 صف.");
                return;
            }
            const rowTag = row.parentElement.tagName === "THEAD" ? "th" : "td";
            const newRow = createTableRow(row.cells.length, rowTag);
            row.parentElement.insertBefore(newRow, before ? row : row.nextSibling);
            focusCell(newRow.cells[Math.min(cell.cellIndex, newRow.cells.length - 1)]);
        }

        function removeTableRow() {
            const cell = selectedCell();
            if (!cell) return;
            const table = cell.closest("table");
            const row = cell.parentElement;
            if (table.rows.length <= 1) {
                table.remove();
                tableTools.hidden = true;
                return;
            }

            const nextRow = row.nextElementSibling || row.previousElementSibling;
            row.remove();
            if (nextRow && nextRow.cells.length > 0) focusCell(nextRow.cells[Math.min(cell.cellIndex, nextRow.cells.length - 1)]);
        }

        function addTableColumn(before) {
            const cell = selectedCell();
            if (!cell) return;
            const table = cell.closest("table");
            if (table.rows[0] && table.rows[0].cells.length >= 20) {
                setEditorStatus(container, "وصل الجدول إلى الحد الأقصى وهو 20 عمودًا.");
                return;
            }
            const columnIndex = cell.cellIndex + (before ? 0 : 1);
            let targetCell = null;

            for (const row of Array.from(table.rows)) {
                const tag = row.parentElement.tagName === "THEAD" ? "th" : "td";
                const newCell = document.createElement(tag);
                newCell.appendChild(document.createElement("br"));
                const reference = row.cells[columnIndex] || null;
                row.insertBefore(newCell, reference);
                if (row === cell.parentElement) targetCell = newCell;
            }

            if (targetCell) focusCell(targetCell);
        }

        function removeTableColumn() {
            const cell = selectedCell();
            if (!cell) return;
            const table = cell.closest("table");
            const columnIndex = cell.cellIndex;
            const columnCount = table.rows[0] ? table.rows[0].cells.length : 0;
            if (columnCount <= 1) {
                for (const row of Array.from(table.rows)) {
                    if (row.cells[0]) row.cells[0].replaceChildren(document.createElement("br"));
                }
                setEditorStatus(container, "يجب أن يبقى في الجدول عمود واحد على الأقل؛ تم مسح محتواه.");
                focusCell(table.rows[0].cells[0]);
                return;
            }

            let nextCell = null;
            for (const row of Array.from(table.rows)) {
                if (row.cells[columnIndex]) {
                    if (row === cell.parentElement) nextCell = row.cells[columnIndex + 1] || row.cells[columnIndex - 1];
                    row.deleteCell(columnIndex);
                }
            }
            if (nextCell && nextCell.isConnected) focusCell(nextCell);
        }

        function toggleTableHeader() {
            const cell = selectedCell();
            if (!cell) return;
            const table = cell.closest("table");
            const firstRow = table.rows[0];
            if (!firstRow) return;

            const hasHeader = firstRow.cells.length > 0 && Array.from(firstRow.cells).every(item => item.tagName === "TH");
            if (hasHeader) {
                const body = table.tBodies[0] || table.createTBody();
                convertRowCells(firstRow, "td");
                body.insertBefore(firstRow, body.firstChild);
                if (table.tHead && table.tHead.rows.length === 0) table.tHead.remove();
            } else {
                const head = table.tHead || table.createTHead();
                convertRowCells(firstRow, "th");
                head.appendChild(firstRow);
            }

            if (firstRow.cells[0]) focusCell(firstRow.cells[0]);
        }

        function convertRowCells(row, tag) {
            for (const oldCell of Array.from(row.cells)) {
                if (oldCell.tagName.toLowerCase() === tag) continue;
                const newCell = document.createElement(tag);
                if (oldCell.style.textAlign) newCell.style.textAlign = oldCell.style.textAlign;
                while (oldCell.firstChild) newCell.appendChild(oldCell.firstChild);
                oldCell.replaceWith(newCell);
            }
        }

        function removeSelectedTable() {
            const cell = selectedCell();
            if (!cell) return;
            const table = cell.closest("table");
            table.remove();
            tableTools.hidden = true;
            surface.focus();
        }

        function focusCell(cell) {
            if (!cell) return;
            surface.focus();
            const range = document.createRange();
            range.selectNodeContents(cell);
            range.collapse(true);
            const selection = window.getSelection();
            selection.removeAllRanges();
            selection.addRange(range);
            saveSelection();
            updateTableTools();
        }

        function insertInlineCode() {
            const selection = currentSelection();
            const selectedText = selection ? selection.toString() : "";
            const value = selectedText || window.prompt("اكتب مقطع الكود القصير:", "const value = 1;");
            if (!value) return;

            const code = document.createElement("code");
            code.textContent = value;
            insertInlineNode(code);
        }

        function insertCodeBlock() {
            const selection = currentSelection();
            const code = document.createElement("code");
            const language = container.querySelector("[data-code-language]").value;
            code.dataset.language = language;
            code.textContent = selection && selection.toString() ? selection.toString() : "اكتب الكود هنا";
            const pre = document.createElement("pre");
            pre.dataset.language = language;
            pre.dir = "ltr";
            pre.appendChild(code);
            insertBlockNode(pre);
        }

        function insertLink() {
            const selection = currentSelection();
            const selectedText = selection ? selection.toString() : "";
            const input = window.prompt("أدخل عنوان الرابط:", "https://");
            if (!input) return;

            const href = normalizeLink(input.trim());
            if (!href) {
                window.alert("استخدم رابطًا يبدأ بـ http أو https أو mailto، أو رابطًا نسبيًا صالحًا.");
                return;
            }

            if (selectedText) {
                surface.focus();
                restoreSelection();
                document.execCommand("createLink", false, href);
            } else {
                const label = window.prompt("النص الذي سيظهر للرابط:", href);
                if (!label) return;
                const link = document.createElement("a");
                link.href = href;
                link.textContent = label;
                insertInlineNode(link);
            }

            saveSelection();
        }

        function insertInlineNode(node) {
            surface.focus();
            const selection = currentSelection();
            if (!selection) {
                const paragraph = document.createElement("p");
                paragraph.appendChild(node);
                surface.appendChild(paragraph);
                focusAfterNode(node);
                return;
            }

            const range = selection.getRangeAt(0);
            range.deleteContents();
            range.insertNode(node);
            focusAfterNode(node);
        }

        function insertBlockNode(node) {
            const selection = currentSelection();
            const selectedText = selection ? selection.toString() : "";
            let host = selection ? getDirectBlock(selection.getRangeAt(0).startContainer) : null;
            if (selection && !selection.getRangeAt(0).collapsed) selection.getRangeAt(0).deleteContents();

            if (host && host.isConnected && host.parentNode) {
                host.parentNode.insertBefore(node, host.nextSibling);
            } else {
                surface.appendChild(node);
            }

            if (node.tagName === "PRE" && selectedText) {
                node.querySelector("code").textContent = selectedText;
            }
            focusAfterNode(node);
        }

        function getDirectBlock(node) {
            let element = node && node.nodeType === Node.TEXT_NODE ? node.parentElement : node;
            if (!element || !surface.contains(element)) return null;

            const cell = element.closest("td, th");
            if (cell && surface.contains(cell)) {
                const table = cell.closest("table");
                if (table && table.parentElement === surface) return table;
            }

            let direct = element;
            while (direct.parentElement && direct.parentElement !== surface) direct = direct.parentElement;
            return direct.parentElement === surface ? direct : null;
        }

        function focusAfterNode(node) {
            surface.focus();
            const range = document.createRange();
            const code = node.querySelector && node.querySelector("code");
            if (code && node.tagName === "PRE") {
                range.selectNodeContents(code);
                range.collapse(false);
            } else {
                range.setStartAfter(node);
                range.collapse(true);
            }

            const selection = window.getSelection();
            selection.removeAllRanges();
            selection.addRange(range);
            saveSelection();
            updateTableTools();
        }

        function togglePreview(button) {
            if (!preview || !previewContent) return;
            if (preview.hidden) {
                renderPreview();
                preview.hidden = false;
                button.textContent = "إخفاء المعاينة";
            } else {
                preview.hidden = true;
                button.textContent = "معاينة الطالب";
            }
        }

        function renderPreview() {
            if (!previewContent) return;
            const clone = surface.cloneNode(true);
            clone.removeAttribute("contenteditable");
            sanitizePreview(clone);
            previewContent.replaceChildren(...Array.from(clone.childNodes));
            decorateCodeBlocks(previewContent);
        }
    }

    function serializeDocument(surface) {
        return {
            format: "baccahub-rich-v1",
            blocks: Array.from(surface.childNodes).flatMap(serializeBlockNode)
        };
    }

    function serializeBlockNode(node) {
        if (node.nodeType === Node.TEXT_NODE) {
            const text = node.nodeValue.replace(/\u00a0/g, " ");
            return text.trim() ? [{ type: "paragraph", runs: [{ text }] }] : [];
        }
        if (node.nodeType !== Node.ELEMENT_NODE) return [];

        const element = node;
        const tag = element.tagName.toLowerCase();
        if (tag === "pre") {
            const code = element.querySelector("code") || element;
            return [{
                type: "code",
                language: sanitizeLanguage(code.dataset.language || element.dataset.language || "text"),
                code: getCodeText(code)
            }];
        }
        if (tag === "table") return [serializeTable(element)];
        if (tag === "ul" || tag === "ol") return [serializeList(element, tag === "ol")];
        if (/^h[1-4]$/.test(tag)) {
            return [{
                type: "heading",
                level: Number(tag[1]),
                align: getAlignment(element),
                color: colorToHex(element.style.color),
                runs: serializeRuns(element)
            }];
        }
        if (tag === "blockquote") {
            return [{ type: "quote", align: getAlignment(element), runs: serializeRuns(element) }];
        }
        if (tag === "div" && Array.from(element.children).some(isBlockElement)) {
            return Array.from(element.childNodes).flatMap(serializeBlockNode);
        }

        return [{
            type: "paragraph",
            align: getAlignment(element),
            runs: serializeRuns(element)
        }];
    }

    function isBlockElement(element) {
        return ["P", "DIV", "H1", "H2", "H3", "H4", "BLOCKQUOTE", "UL", "OL", "TABLE", "PRE"].includes(element.tagName);
    }

    function serializeRuns(root, options) {
        const runs = [];
        const base = options || { bold: false, italic: false, underline: false, strike: false, inlineCode: false, color: null, link: null };

        function append(text, marks) {
            if (!text) return;
            const run = { text, ...marks };
            const last = runs[runs.length - 1];
            if (last && last.bold === run.bold && last.italic === run.italic && last.underline === run.underline &&
                last.strike === run.strike && last.inlineCode === run.inlineCode && last.color === run.color && last.link === run.link) {
                last.text += text;
            } else {
                runs.push(run);
            }
        }

        function walk(node, marks) {
            if (node.nodeType === Node.TEXT_NODE) {
                append(node.nodeValue.replace(/\u00a0/g, " "), marks);
                return;
            }
            if (node.nodeType !== Node.ELEMENT_NODE) return;

            const element = node;
            const tag = element.tagName.toLowerCase();
            if (tag === "br") {
                append("\n", marks);
                return;
            }
            if (tag === "ul" || tag === "ol") return;

            const next = { ...marks };
            if (tag === "strong" || tag === "b") next.bold = true;
            if (tag === "em" || tag === "i") next.italic = true;
            if (tag === "u") next.underline = true;
            if (tag === "s" || tag === "del" || tag === "strike") next.strike = true;
            if (tag === "code" && !element.closest("pre")) next.inlineCode = true;
            if (element.style.fontWeight === "bold" || Number.parseInt(element.style.fontWeight, 10) >= 600) next.bold = true;
            if (element.style.fontStyle === "italic") next.italic = true;
            const decoration = element.style.textDecorationLine || element.style.textDecoration;
            if (decoration.includes("underline")) next.underline = true;
            if (decoration.includes("line-through")) next.strike = true;
            const color = colorToHex(element.style.color || element.getAttribute("color") || "");
            if (color) next.color = color;
            if (tag === "a") {
                const href = normalizeLink(element.getAttribute("href") || "");
                if (href) next.link = href;
            }

            for (const child of Array.from(element.childNodes)) walk(child, next);
        }

        for (const child of Array.from(root.childNodes)) walk(child, base);
        return runs;
    }

    function serializeList(list, ordered) {
        return {
            type: ordered ? "orderedList" : "bulletList",
            items: Array.from(list.children)
                .filter(item => item.tagName === "LI")
                .map(item => ({ runs: serializeRuns(item) }))
        };
    }

    function serializeTable(table) {
        const rows = Array.from(table.rows).filter(row => row.closest("table") === table);
        const firstRow = rows[0];
        const headerRow = Boolean(table.tHead && firstRow && firstRow.parentElement === table.tHead) ||
            Boolean(firstRow && Array.from(firstRow.cells).length > 0 && Array.from(firstRow.cells).every(cell => cell.tagName === "TH"));
        return {
            type: "table",
            headerRow,
            rows: rows.map(row => ({
                cells: Array.from(row.cells).map(cell => ({ runs: serializeRuns(cell) }))
            }))
        };
    }

    function getAlignment(element) {
        const alignment = (element.style.textAlign || element.getAttribute("align") || "").toLowerCase();
        return ["left", "right", "center", "justify"].includes(alignment) ? alignment : null;
    }

    function handleCodeCopy(event) {
        if (!(event.target instanceof Element)) return;
        const button = event.target.closest("[data-copy-code]");
        if (!button) return;

        const block = button.closest(".lesson-code-block");
        const code = block && block.querySelector("pre code");
        if (!code) return;

        const originalLabel = button.textContent;
        copyText(code.textContent).then(function () {
            button.textContent = "تم النسخ";
        }).catch(function () {
            button.textContent = "تعذر النسخ";
        }).finally(function () {
            window.setTimeout(function () { button.textContent = originalLabel; }, 1600);
        });
    }

    function sanitizePreview(root) {
        const allowed = new Set(["H1", "H2", "H3", "H4", "P", "DIV", "BR", "STRONG", "B", "EM", "I", "U", "S", "DEL", "UL", "OL", "LI", "A", "TABLE", "THEAD", "TBODY", "TR", "TH", "TD", "PRE", "CODE", "BLOCKQUOTE", "HR", "SPAN"]);
        const dangerous = new Set(["SCRIPT", "STYLE", "IFRAME", "OBJECT", "EMBED", "SVG", "MATH"]);

        for (const element of Array.from(root.children)) {
            if (element.tagName === "FONT") {
                const replacement = document.createElement("span");
                const color = colorToHex(element.getAttribute("color") || element.style.color || "");
                if (color) replacement.style.color = color;
                while (element.firstChild) replacement.appendChild(element.firstChild);
                sanitizePreview(replacement);
                element.replaceWith(replacement);
                continue;
            }

            if (!allowed.has(element.tagName)) {
                if (dangerous.has(element.tagName)) {
                    element.remove();
                } else {
                    sanitizePreview(element);
                    element.replaceWith(...Array.from(element.childNodes));
                }
                continue;
            }

            for (const attribute of Array.from(element.attributes)) {
                if (attribute.name === "href" && element.tagName === "A" && normalizeLink(attribute.value)) continue;
                if (attribute.name === "data-language" && ["PRE", "CODE"].includes(element.tagName) && /^[a-z\d_+#.-]{1,24}$/i.test(attribute.value)) continue;
                if (attribute.name === "style") {
                    const color = colorToHex(element.style.color);
                    const alignment = ["left", "right", "center", "justify"].includes(element.style.textAlign) ? element.style.textAlign : "";
                    element.removeAttribute("style");
                    if (color && ["SPAN", "H1", "H2", "H3", "H4"].includes(element.tagName)) element.style.color = color;
                    if (alignment && ["P", "H1", "H2", "H3", "H4", "BLOCKQUOTE"].includes(element.tagName)) element.style.textAlign = alignment;
                    continue;
                }
                element.removeAttribute(attribute.name);
            }

            if (element.tagName === "A" && !normalizeLink(element.getAttribute("href") || "")) element.removeAttribute("href");
            sanitizePreview(element);
        }
    }

    function decorateCodeBlocks(root) {
        for (const pre of Array.from(root.querySelectorAll("pre"))) {
            let code = pre.querySelector("code");
            if (!code) {
                code = document.createElement("code");
                code.textContent = getCodeText(pre);
                pre.replaceChildren(code);
            } else {
                code.textContent = getCodeText(code);
            }

            const language = sanitizeLanguage(code.dataset.language || pre.dataset.language || "text");
            code.dataset.language = language;
            const card = document.createElement("div");
            card.className = "lesson-code-block";
            const header = document.createElement("div");
            header.className = "lesson-code-toolbar";
            header.dir = "ltr";
            const label = document.createElement("span");
            label.textContent = language;
            const button = document.createElement("button");
            button.type = "button";
            button.className = "lesson-copy-button";
            button.dataset.copyCode = "";
            button.textContent = "نسخ الكود";
            header.append(label, button);
            pre.replaceWith(card);
            card.append(header, pre);
        }

        highlightCodeBlocks(root);
    }

    function highlightCodeBlocks(root) {
        const keywords = {
            javascript: "const let var function return if else for while do switch case break continue class extends new import from export default async await try catch finally throw true false null undefined this",
            typescript: "const let var function return if else for while do switch case break continue class extends new import from export default async await try catch finally throw true false null undefined interface type enum implements public private readonly",
            python: "def class return if elif else for while in import from as try except finally raise with lambda yield async await True False None self pass break continue",
            csharp: "using namespace public private protected internal static void string int bool var return if else for foreach while class new async await null true false this",
            java: "package import public private protected static void String int boolean var return if else for while class new null true false this extends implements",
            cpp: "include using namespace public private protected static void int bool auto return if else for while class struct new nullptr true false this const",
            sql: "select from where join inner left right on as insert into values update set delete create table primary key not null and or order by group having count",
            bash: "if then else fi for in do done function case esac echo export local return",
            css: "color background display position margin padding border width height flex grid align-items justify-content font-size font-weight"
        };
        const aliases = { js: "javascript", ts: "typescript", py: "python", cs: "csharp", "c#": "csharp", "c++": "cpp", sh: "bash", shell: "bash" };

        root.querySelectorAll(".lesson-content pre code[data-language], .lesson-editor-preview-content pre code[data-language]").forEach(function (code) {
            const rawLanguage = code.dataset.language.toLowerCase();
            const language = aliases[rawLanguage] || rawLanguage;
            const wordSet = new Set((keywords[language] || "").split(/\s+/));
            const lineComment = language === "python" || language === "bash" ? "#[^\\n]*" : language === "sql" ? "--[^\\n]*" : "//[^\\n]*";
            const blockComment = language === "html" ? "<!--[\\s\\S]*?-->" : "/\\*[\\s\\S]*?\\*/";
            const tokens = new RegExp("(" + blockComment + "|" + lineComment + "|\"(?:\\\\.|[^\"\\\\])*\"|'(?:\\\\.|[^'\\\\])*'|`(?:\\\\.|[^`\\\\])*`|\\b\\d+(?:\\.\\d+)?\\b|[A-Za-z_$][\\w$]*)", "g");
            const source = code.textContent;
            const fragment = document.createDocumentFragment();
            let offset = 0;
            let match;

            while ((match = tokens.exec(source)) !== null) {
                fragment.appendChild(document.createTextNode(source.slice(offset, match.index)));
                const token = match[0];
                const span = document.createElement("span");
                if (token.startsWith("//") || token.startsWith("/*") || token.startsWith("#") || token.startsWith("--") || token.startsWith("<!--")) {
                    span.className = "syntax-comment";
                } else if (/^["'`]/.test(token)) {
                    span.className = "syntax-string";
                } else if (/^\d/.test(token)) {
                    span.className = "syntax-number";
                } else if (wordSet.has(token)) {
                    span.className = "syntax-keyword";
                }

                if (span.className) {
                    span.textContent = token;
                    fragment.appendChild(span);
                } else {
                    fragment.appendChild(document.createTextNode(token));
                }
                offset = tokens.lastIndex;
            }

            fragment.appendChild(document.createTextNode(source.slice(offset)));
            code.replaceChildren(fragment);
        });
    }

    function getCodeText(root) {
        let text = "";

        function appendChildren(parent) {
            for (const child of parent.childNodes) {
                const isLine = child.nodeType === Node.ELEMENT_NODE && ["DIV", "P"].includes(child.tagName);
                if (isLine && text && !text.endsWith("\n")) text += "\n";

                if (child.nodeType === Node.TEXT_NODE) {
                    text += child.nodeValue;
                } else if (child.nodeType === Node.ELEMENT_NODE && child.tagName === "BR") {
                    text += "\n";
                } else if (child.nodeType === Node.ELEMENT_NODE) {
                    appendChildren(child);
                }

                if (isLine && child.nextSibling && !text.endsWith("\n")) text += "\n";
            }
        }

        appendChildren(root);
        return text.replace(/\u00a0/g, " ");
    }

    function normalizeLink(value) {
        if (!value || value.startsWith("//") || value.startsWith("\\\\") || /[\u0000-\u001f]/.test(value)) return null;
        const scheme = value.match(/^([a-z][a-z\d+.-]*):/i);
        if (scheme && !["http", "https", "mailto"].includes(scheme[1].toLowerCase())) return null;
        return value;
    }

    function sanitizeLanguage(value) {
        return /^[a-z\d_+#.-]{1,24}$/i.test(value) ? value : "text";
    }

    function colorToHex(value) {
        if (/^#[0-9a-f]{6}$/i.test(value)) return value.toLowerCase();
        const rgb = value.match(/^rgba?\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)/i);
        return rgb ? "#" + rgb.slice(1, 4).map(channel => Number(channel).toString(16).padStart(2, "0")).join("") : null;
    }

    function setEditorStatus(container, message) {
        let status = container.querySelector("[data-editor-status]");
        if (!status) {
            status = document.createElement("span");
            status.className = "lesson-editor-status";
            status.dataset.editorStatus = "";
            status.setAttribute("role", "status");
            container.querySelector(".lesson-editor-footer").appendChild(status);
        }
        status.textContent = message;
    }

    async function copyText(text) {
        if (navigator.clipboard && window.isSecureContext) {
            try {
                await navigator.clipboard.writeText(text);
                return;
            } catch {
                // Use the browser copy command when clipboard permission is unavailable.
            }
        }

        const input = document.createElement("textarea");
        input.value = text;
        input.setAttribute("readonly", "");
        input.style.position = "fixed";
        input.style.opacity = "0";
        document.body.appendChild(input);
        input.select();
        const copied = document.execCommand("copy");
        input.remove();
        if (!copied) throw new Error("Clipboard copy is unavailable.");
    }
})();