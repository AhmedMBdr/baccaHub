using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Web.Helpers
{
    public sealed record LessonContentSegment(bool IsCode, string Text, string? Language = null, bool IsRich = false);

    public static class LessonContentParser
    {
        private const string RichFormat = "baccahub-rich-v1";
        private static readonly HtmlEncoder Encoder = HtmlEncoder.Default;
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            MaxDepth = 32
        };

        public static string NormalizeForStorage(string content)
        {
            ArgumentNullException.ThrowIfNull(content);
            if (!TryReadRichDocument(content, out var document))
            {
                return content;
            }

            var normalized = NormalizeDocument(document);
            return HasVisibleContent(normalized) ? JsonSerializer.Serialize(normalized, JsonOptions) : string.Empty;
        }

        public static string RenderEditorHtml(string content)
        {
            ArgumentNullException.ThrowIfNull(content);
            if (TryReadRichDocument(content, out var document))
            {
                return RenderDocument(NormalizeDocument(document), forEditor: true);
            }

            var html = new StringBuilder();
            foreach (var segment in ParseLegacy(content))
            {
                if (segment.IsCode)
                {
                    AppendEditorCode(html, segment.Text, segment.Language ?? "text");
                }
                else
                {
                    AppendLegacyText(html, segment.Text);
                }
            }

            return html.ToString();
        }

        public static IReadOnlyList<LessonContentSegment> Parse(string content)
        {
            ArgumentNullException.ThrowIfNull(content);
            if (TryReadRichDocument(content, out var document))
            {
                return new[] { new LessonContentSegment(false, RenderDocument(NormalizeDocument(document), forEditor: false), IsRich: true) };
            }

            return ParseLegacy(content);
        }

        private static bool TryReadRichDocument(string content, out RichDocument document)
        {
            document = new RichDocument();
            if (!content.AsSpan().TrimStart().StartsWith("{", StringComparison.Ordinal))
            {
                return false;
            }

            try
            {
                var parsed = JsonSerializer.Deserialize<RichDocument>(content, JsonOptions);
                if (parsed?.Format != RichFormat || parsed.Blocks is null)
                {
                    return false;
                }

                document = parsed;
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private static RichDocument NormalizeDocument(RichDocument document)
        {
            var blocks = new List<RichBlock>();
            foreach (var block in document.Blocks ?? [])
            {
                if (block is null)
                {
                    continue;
                }

                var type = block.Type?.ToLowerInvariant();
                if (type is not ("paragraph" or "heading" or "quote" or "bulletlist" or "orderedlist" or "table" or "code"))
                {
                    continue;
                }

                blocks.Add(new RichBlock
                {
                    Type = type,
                    Level = Math.Clamp(block.Level, 1, 4),
                    Align = NormalizeAlignment(block.Align),
                    Color = type == "heading" ? SanitizeColor(block.Color) : null,
                    Runs = NormalizeRuns(block.Runs),
                    Items = (block.Items ?? []).Take(200).Select(item => new RichListItem { Runs = NormalizeRuns(item?.Runs) }).ToList(),
                    HeaderRow = block.HeaderRow,
                    Rows = (block.Rows ?? []).Take(200).Select(row => new RichTableRow
                    {
                        Cells = (row?.Cells ?? []).Take(20).Select(cell => new RichTableCell { Runs = NormalizeRuns(cell?.Runs) }).ToList()
                    }).ToList(),
                    Code = type == "code" ? block.Code ?? string.Empty : null,
                    Language = type == "code" ? SanitizeLanguage(block.Language) : null
                });
            }

            return new RichDocument { Format = RichFormat, Blocks = blocks };
        }

        private static List<RichRun> NormalizeRuns(IEnumerable<RichRun>? runs)
        {
            return (runs ?? []).Take(5000).Where(run => run is not null).Select(run => new RichRun
            {
                Text = run.Text ?? string.Empty,
                Bold = run.Bold,
                Italic = run.Italic,
                Underline = run.Underline,
                Strike = run.Strike,
                InlineCode = run.InlineCode,
                Color = SanitizeColor(run.Color),
                Link = SanitizeLink(run.Link)
            }).ToList();
        }

        private static bool HasVisibleContent(RichDocument document)
        {
            return document.Blocks.Any(block => block.Type switch
            {
                "code" => !string.IsNullOrWhiteSpace(block.Code),
                "table" => block.Rows.Any(row => row.Cells.Any(cell => cell.Runs.Any(run => !string.IsNullOrWhiteSpace(run.Text)))),
                "bulletlist" or "orderedlist" => block.Items.Any(item => item.Runs.Any(run => !string.IsNullOrWhiteSpace(run.Text))),
                _ => block.Runs.Any(run => !string.IsNullOrWhiteSpace(run.Text))
            });
        }

        private static string RenderDocument(RichDocument document, bool forEditor)
        {
            var html = new StringBuilder();
            foreach (var block in document.Blocks)
            {
                switch (block.Type)
                {
                    case "heading":
                        var headingTag = "h" + block.Level;
                        html.Append('<').Append(headingTag).Append(BlockStyleAttribute(block.Align, block.Color)).Append('>');
                        AppendRuns(html, block.Runs);
                        html.Append("</").Append(headingTag).Append('>');
                        break;
                    case "quote":
                        html.Append("<blockquote").Append(AlignmentAttribute(block.Align)).Append('>');
                        AppendRuns(html, block.Runs);
                        html.Append("</blockquote>");
                        break;
                    case "bulletlist":
                    case "orderedlist":
                        var listTag = block.Type == "orderedlist" ? "ol" : "ul";
                        html.Append('<').Append(listTag).Append('>');
                        foreach (var item in block.Items)
                        {
                            html.Append("<li>");
                            AppendRuns(html, item.Runs);
                            html.Append("</li>");
                        }

                        html.Append("</").Append(listTag).Append('>');
                        break;
                    case "table":
                        AppendTable(html, block);
                        break;
                    case "code":
                        if (forEditor)
                        {
                            AppendEditorCode(html, block.Code ?? string.Empty, block.Language ?? "text");
                        }
                        else
                        {
                            AppendStudentCode(html, block.Code ?? string.Empty, block.Language ?? "text");
                        }

                        break;
                    default:
                        html.Append("<p").Append(AlignmentAttribute(block.Align)).Append('>');
                        AppendRuns(html, block.Runs);
                        html.Append("</p>");
                        break;
                }
            }

            return html.ToString();
        }

        private static void AppendRuns(StringBuilder html, IEnumerable<RichRun> runs)
        {
            var hasContent = false;
            foreach (var run in runs)
            {
                var runText = run.Text ?? string.Empty;
                if (runText.Length == 0)
                {
                    continue;
                }

                hasContent = true;
                var text = Encoder.Encode(runText).Replace("\n", "<br>", StringComparison.Ordinal);
                if (run.InlineCode)
                {
                    text = "<code>" + text + "</code>";
                }

                if (run.Bold) text = "<strong>" + text + "</strong>";
                if (run.Italic) text = "<em>" + text + "</em>";
                if (run.Underline) text = "<u>" + text + "</u>";
                if (run.Strike) text = "<s>" + text + "</s>";
                if (run.Color is not null) text = "<span style=\"color:" + run.Color + "\">" + text + "</span>";
                if (run.Link is not null) text = "<a href=\"" + Encoder.Encode(run.Link) + "\">" + text + "</a>";
                html.Append(text);
            }

            if (!hasContent)
            {
                html.Append("<br>");
            }
        }

        private static void AppendTable(StringBuilder html, RichBlock block)
        {
            html.Append("<div class=\"lesson-table-wrap\"><table>");
            var firstBodyRow = block.HeaderRow && block.Rows.Count > 0 ? 1 : 0;
            if (block.HeaderRow && block.Rows.Count > 0)
            {
                html.Append("<thead>");
                AppendTableRow(html, block.Rows[0], isHeader: true);
                html.Append("</thead>");
            }

            if (firstBodyRow < block.Rows.Count)
            {
                html.Append("<tbody>");
                for (var rowIndex = firstBodyRow; rowIndex < block.Rows.Count; rowIndex++)
                {
                    AppendTableRow(html, block.Rows[rowIndex], isHeader: false);
                }

                html.Append("</tbody>");
            }
            else if (!block.HeaderRow || block.Rows.Count == 0)
            {
                html.Append("<tbody></tbody>");
            }

            html.Append("</table></div>");
        }

        private static void AppendEditorCode(StringBuilder html, string code, string language)
        {
            var safeLanguage = SanitizeLanguage(language);
            html.Append("<pre data-language=\"").Append(safeLanguage).Append("\"><code data-language=\"").Append(safeLanguage).Append("\">")
                .Append(Encoder.Encode(code)).Append("</code></pre>");
        }

        private static void AppendStudentCode(StringBuilder html, string code, string language)
        {
            var safeLanguage = SanitizeLanguage(language);
            html.Append("<div class=\"lesson-code-block\"><div class=\"lesson-code-toolbar\" dir=\"ltr\"><span>")
                .Append(Encoder.Encode(safeLanguage))
                .Append("</span><button type=\"button\" class=\"lesson-copy-button\" data-copy-code>نسخ الكود</button></div><pre dir=\"ltr\"><code data-language=\"")
                .Append(safeLanguage).Append("\">").Append(Encoder.Encode(code)).Append("</code></pre></div>");
        }

        private static void AppendTableRow(StringBuilder html, RichTableRow row, bool isHeader)
        {
            html.Append("<tr>");
            foreach (var cell in row.Cells)
            {
                var tag = isHeader ? "th" : "td";
                html.Append('<').Append(tag).Append('>');
                AppendRuns(html, cell.Runs);
                html.Append("</").Append(tag).Append('>');
            }

            html.Append("</tr>");
        }

        private static void AppendLegacyText(StringBuilder html, string text)
        {
            if (text.Length == 0)
            {
                return;
            }

            foreach (var paragraph in text.Split("\n\n", StringSplitOptions.None))
            {
                if (paragraph.Length == 0)
                {
                    continue;
                }

                html.Append("<p>");
                var lines = paragraph.Split('\n');
                for (var index = 0; index < lines.Length; index++)
                {
                    if (index > 0) html.Append("<br>");
                    html.Append(Encoder.Encode(lines[index]));
                }

                html.Append("</p>");
            }
        }

        private static IReadOnlyList<LessonContentSegment> ParseLegacy(string content)
        {
            var normalizedContent = content.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
            var segments = new List<LessonContentSegment>();
            var currentText = new StringBuilder();
            var isCode = false;
            var language = "text";
            var hasLine = false;

            foreach (var line in normalizedContent.Split('\n'))
            {
                if (line.StartsWith("```", StringComparison.Ordinal))
                {
                    AddLegacySegment(segments, currentText, isCode, language);
                    currentText.Clear();
                    hasLine = false;
                    if (isCode)
                    {
                        isCode = false;
                        language = "text";
                    }
                    else
                    {
                        language = SanitizeLanguage(line[3..].Trim());
                        isCode = true;
                    }

                    continue;
                }

                if (hasLine) currentText.Append('\n');
                currentText.Append(line);
                hasLine = true;
            }

            AddLegacySegment(segments, currentText, isCode, language);
            return segments;
        }

        private static void AddLegacySegment(List<LessonContentSegment> segments, StringBuilder text, bool isCode, string language)
        {
            if (text.Length > 0)
            {
                segments.Add(new LessonContentSegment(isCode, text.ToString(), isCode ? language : null));
            }
        }

        private static string? SanitizeColor(string? color)
        {
            return color is { Length: 7 } && color[0] == '#' && color.AsSpan(1).ToString().All(Uri.IsHexDigit)
                ? color.ToLowerInvariant()
                : null;
        }

        private static string? SanitizeLink(string? link)
        {
            if (string.IsNullOrWhiteSpace(link) || link.Any(char.IsControl) || link.StartsWith("//", StringComparison.Ordinal) || link.StartsWith("\\\\", StringComparison.Ordinal))
            {
                return null;
            }

            if (Uri.TryCreate(link, UriKind.Absolute, out var uri))
            {
                return uri.Scheme is "http" or "https" or "mailto" ? link : null;
            }

            return Uri.TryCreate(link, UriKind.Relative, out _) ? link : null;
        }

        private static string SanitizeLanguage(string? language)
        {
            return language is { Length: > 0 and <= 24 } && language.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '+' or '#' or '-' or '.')
                ? language
                : "text";
        }

        private static string? NormalizeAlignment(string? alignment)
        {
            if (alignment is null)
            {
                return null;
            }

            var normalized = alignment.ToLowerInvariant();
            return normalized is "left" or "right" or "center" or "justify" ? normalized : null;
        }

        private static string AlignmentAttribute(string? alignment)
        {
            return BlockStyleAttribute(alignment, null);
        }

        private static string BlockStyleAttribute(string? alignment, string? color)
        {
            var safeAlignment = NormalizeAlignment(alignment);
            var safeColor = SanitizeColor(color);
            if (safeAlignment is null && safeColor is null)
            {
                return string.Empty;
            }

            var style = new StringBuilder();
            if (safeAlignment is not null) style.Append("text-align:").Append(safeAlignment).Append(';');
            if (safeColor is not null) style.Append("color:").Append(safeColor).Append(';');
            style.Length--;
            return " style=\"" + style + "\"";
        }

        private sealed class RichDocument
        {
            public RichDocument()
            {
            }

            public string? Format { get; set; }
            public List<RichBlock>? Blocks { get; set; } = [];
        }

        private sealed class RichBlock
        {
            public RichBlock()
            {
            }

            public string? Type { get; set; }
            public int Level { get; set; }
            public string? Align { get; set; }
            public string? Color { get; set; }
            public List<RichRun>? Runs { get; set; } = [];
            public List<RichListItem>? Items { get; set; } = [];
            public bool HeaderRow { get; set; }
            public List<RichTableRow>? Rows { get; set; } = [];
            public string? Code { get; set; }
            public string? Language { get; set; }
        }

        private sealed class RichRun
        {
            public RichRun()
            {
            }

            public string? Text { get; set; }
            public bool Bold { get; set; }
            public bool Italic { get; set; }
            public bool Underline { get; set; }
            public bool Strike { get; set; }
            public bool InlineCode { get; set; }
            public string? Color { get; set; }
            public string? Link { get; set; }
        }

        private sealed class RichListItem
        {
            public RichListItem()
            {
            }

            public List<RichRun>? Runs { get; set; } = [];
        }

        private sealed class RichTableRow
        {
            public RichTableRow()
            {
            }

            public List<RichTableCell>? Cells { get; set; } = [];
        }

        private sealed class RichTableCell
        {
            public RichTableCell()
            {
            }

            public List<RichRun>? Runs { get; set; } = [];
        }
    }
}