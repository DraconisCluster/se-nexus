using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Windows.Documents;
using System.Windows.Media;
using NLog;
using NLog.Layouts;
using NLog.Targets;

namespace NGController.Logging
{
    [Target("FlowDocument")]
    public sealed class FlowDocumentTarget : Target
    {
        public const string NLogName = "wpf";
        private const int MaxLines = 500;

        private ConcurrentQueue<LogEventInfo> preAttachQueue = new ConcurrentQueue<LogEventInfo>();

        private FlowDocument _document;
        private readonly Paragraph _paragraph = new Paragraph() { TextAlignment = System.Windows.TextAlignment.Left };
        private FontFamily fontFamily = new FontFamily("Consolas");
        private const int fontSize = 12;

        private readonly SimpleLayout prefixLayout;
        private readonly SimpleLayout postfixLayout;
        private readonly SimpleLayout combinedLayout;

        public FlowDocumentTarget()
        {
            Name = NLogName;

            string prefix = "${date:format=hh\\:mm\\:ss\\.fff\\ tt} ${pad:padding=-8:inner=[${level:uppercase=true}]}";
            string postfix = "${logger:shortName=true}: ${message:withException=true}\n";

            prefixLayout = new SimpleLayout(prefix);
            postfixLayout = new SimpleLayout(postfix);
            combinedLayout = new SimpleLayout(prefix + postfix);
        }

        public void Attach(FlowDocument document)
        {
            _document = document;
            _document.Blocks.Add(_paragraph);
            while (preAttachQueue.Count > 0)
            {
                while (preAttachQueue.TryDequeue(out LogEventInfo logEvent))
                    WriteEventToDocument(logEvent);
            }
        }

        /// <inheritdoc />
        protected override void Write(LogEventInfo logEvent)
        {
            try
            {
                if (_document == null)
                {
                    preAttachQueue.Enqueue(logEvent);
                    while (preAttachQueue.Count > MaxLines)
                    {
                        if (!preAttachQueue.TryDequeue(out _))
                            break;
                    }
                }
                else
                {
                    _document.Dispatcher.BeginInvoke(() =>
                    {
                        try
                        {
                            WriteEventToDocument(logEvent);
                        }
                        catch (Exception ex)
                        {
                            // Exceptions will not propagate in here so we need to catch it
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                // Ignore exceptions (and dont log them so that we dont create an infinite loop)
            }
        }

        private void WriteEventToDocument(LogEventInfo logEvent)
        {
            string prefixText;

            // Render the log as one inline if the color has not been customized
            bool hasPostfix = TryGetColor(logEvent, out Brush postfixColor);
            if (!hasPostfix)
                prefixText = combinedLayout.Render(logEvent);
            else
                prefixText = prefixLayout.Render(logEvent);

            Run prefix = new Run(prefixText)
            {
                Foreground = LogLevelColors[logEvent.Level],
                FontSize = fontSize,
                FontFamily = fontFamily,
            };
            InlineCollection inlines = _paragraph.Inlines;
            inlines.Add(prefix);

            if (hasPostfix)
            {
                Run postfix = new Run(postfixLayout.Render(logEvent))
                {
                    Foreground = postfixColor,
                    FontSize = fontSize,
                    FontFamily = fontFamily,
                };
                inlines.Add(postfix);
            }

            // A massive paragraph slows the UI down
            if (inlines.Count > MaxLines)
            {
                // Delete inlines until a newline character is reached
                for (int i = 0; i < inlines.Count; i++)
                {
                    Inline topInline = inlines.FirstInline;
                    inlines.Remove(topInline);
                    if (topInline is Run run && (run.Text.EndsWith('\n') || run.Text.EndsWith('\r')))
                        break;
                }
            }
        }

        public static bool TryGetColor(LogEventInfo logEvent, out Brush color)
        {
            if (logEvent.Parameters != null && logEvent.Parameters.Length > 0)
            {
                object firstArg = logEvent.Parameters[0];
                if (firstArg is LogColor lineColor)
                {
                    color = new SolidColorBrush(Color.FromRgb(lineColor.R, lineColor.G, lineColor.B));
                    return true;
                }
                else if (firstArg is Color logColor)
                {
                    color = new SolidColorBrush(logColor);
                    return true;
                }
                else if (firstArg is Brush brush)
                {
                    color = brush;
                    return true;
                }
            }
            color = default;
            return false;
        }

        private static readonly Dictionary<LogLevel, SolidColorBrush> LogLevelColors = new Dictionary<LogLevel, SolidColorBrush>
        {
            [LogLevel.Trace] = Brushes.DimGray,
            [LogLevel.Debug] = Brushes.DarkGray,
            [LogLevel.Info] = Brushes.White,
            [LogLevel.Warn] = Brushes.Magenta,
            [LogLevel.Error] = Brushes.Yellow,
            [LogLevel.Fatal] = Brushes.Red,
        };
    }
}
