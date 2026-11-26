using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace QLThuVien.GUI.Views.TroLyAI
{
    public static class ChatMarkdown
    {
        public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
            "Text", typeof(string), typeof(ChatMarkdown), new PropertyMetadata(null, OnTextChanged));

        private static readonly Regex Heading = new Regex(@"^ {0,3}(?<marker>#{1,6})[ \t]+(?<text>.+?)(?:[ \t]+#+)?[ \t]*$");
        private static readonly Regex Bullet = new Regex(@"^([ \t]*)[-+*][ \t]+(?=\S)");
        private static readonly Regex Fence = new Regex(@"^ {0,3}(?<marker>`{3,}|~{3,})(?<info>.*)$");
        private static readonly Regex Inline = new Regex(
            @"\\(?<escaped>[\\`*_~#])"
            + @"|(?<!`)(?<ticks>`+)(?!`)(?<code>[^`]+)\k<ticks>(?!`)"
            + @"|(?<marker>(?<!\*)\*{1,3}(?!\*)|(?<![\w_])_{1,3}(?!_)|(?<!~)~~(?!~))"
            + @"(?!\s)(?<formatted>(?:\\[\\`*_~#]|[^\\]|\\(?![\\`*_~#]))+?)(?<!\s)\k<marker>"
            + @"(?(?<=\*)(?!\*)|(?(?<=_)(?![\w_])|(?!~)))");

        private static readonly FontFamily CodeFont = new FontFamily("Consolas");

        public static string GetText(DependencyObject element) => (string)element.GetValue(TextProperty);

        public static void SetText(DependencyObject element, string value) => element.SetValue(TextProperty, value);

        private static void OnTextChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            var box = (RichTextBox)element;
            var document = new FlowDocument { PagePadding = new Thickness(0) };
            var paragraph = new Paragraph { Margin = new Thickness(0) };
            document.Blocks.Add(paragraph);
            box.Document = document;

            string fence = null;
            bool hasLine = false;
            string text = (args.NewValue as string ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
            foreach (string line in text.Split('\n'))
            {
                var fenceMatch = Fence.Match(line);
                if (fenceMatch.Success)
                {
                    string marker = fenceMatch.Groups["marker"].Value;
                    if (fence == null)
                    {
                        fence = marker;
                        continue;
                    }

                    if (marker[0] == fence[0] && marker.Length >= fence.Length
                        && string.IsNullOrWhiteSpace(fenceMatch.Groups["info"].Value))
                    {
                        fence = null;
                        continue;
                    }
                }

                if (hasLine) paragraph.Inlines.Add(new LineBreak());
                hasLine = true;

                if (fence != null)
                {
                    paragraph.Inlines.Add(new Run(line) { FontFamily = CodeFont });
                    continue;
                }

                var heading = Heading.Match(line);
                if (heading.Success)
                {
                    double size = heading.Groups["marker"].Length <= 2 ? box.FontSize + 2 : box.FontSize;
                    var title = new Span { FontSize = size, FontWeight = FontWeights.Bold };
                    AppendInlines(title.Inlines, heading.Groups["text"].Value);
                    paragraph.Inlines.Add(title);
                }
                else
                {
                    AppendInlines(paragraph.Inlines, Bullet.Replace(line, "$1• ", 1));
                }
            }
        }

        private static void AppendInlines(InlineCollection inlines, string text)
        {
            int position = 0;
            foreach (Match match in Inline.Matches(text))
            {
                if (match.Index > position)
                    inlines.Add(new Run(text.Substring(position, match.Index - position)));

                if (match.Groups["escaped"].Success)
                {
                    inlines.Add(new Run(match.Groups["escaped"].Value));
                }
                else if (match.Groups["code"].Success)
                {
                    inlines.Add(new Run(match.Groups["code"].Value) { FontFamily = CodeFont });
                }
                else
                {
                    string marker = match.Groups["marker"].Value;
                    var span = new Span();
                    if (marker[0] == '~')
                        span.TextDecorations = TextDecorations.Strikethrough;
                    else
                    {
                        if (marker.Length >= 2) span.FontWeight = FontWeights.Bold;
                        if (marker.Length != 2) span.FontStyle = FontStyles.Italic;
                    }

                    AppendInlines(span.Inlines, match.Groups["formatted"].Value);
                    inlines.Add(span);
                }

                position = match.Index + match.Length;
            }

            if (position < text.Length)
                inlines.Add(new Run(text.Substring(position)));
        }
    }
}
