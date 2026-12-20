using NLog;
using NLog.Layouts;
using NLog.Targets;
using Spectre.Console;
using System;
using System.Windows.Media;

namespace NGController.Logging
{
    [Target("ColoredConsole")]
    public class ColoredConsole : TargetWithLayout
    {
        private readonly SimpleLayout prefixLayout;
        private readonly SimpleLayout postfixLayout;
        private readonly SimpleLayout combinedLayout;

        public ColoredConsole()
        {
            string prefix = "${date:format=hh\\:mm\\:ss\\.fff\\ tt} ${pad:padding=-8:inner=[${level:uppercase=true}]}";
            string postfix = "${logger:shortName=true}: ${message:withException=true}\n";

            prefixLayout = new SimpleLayout(prefix);
            postfixLayout = new SimpleLayout(postfix);
            combinedLayout = new SimpleLayout(prefix + postfix);
        }


        protected override void Write(LogEventInfo logEvent)
        {
            string logMessage = this.Layout.Render(logEvent);
            string prefixText;

            bool hasPostfix = FlowDocumentTarget.TryGetColor(logEvent, out Brush postfixColor);
            string formattedMessage = string.Empty;
            if (!hasPostfix)
                prefixText = combinedLayout.Render(logEvent);
            else
                prefixText = prefixLayout.Render(logEvent);



            switch (logEvent.Level.Name)
            {
                case "Info":
                    
                    if(hasPostfix)
                    {
                        formattedMessage = $"{Markup.Escape(prefixText)}[{ConvertBrushToHex(postfixColor)}]{Markup.Escape(postfixLayout.Render(logEvent))}[/]";
                    }
                    else
                    {
                        formattedMessage = $"{Markup.Escape(prefixText)}";
                    }

                    break;

                case "Warn":
                    formattedMessage = $"[yellow]{Markup.Escape(prefixText)}[/]";
                    break;
                case "Error":
                   formattedMessage = $"[red bold]{Markup.Escape(prefixText)}[/]";
                    break;
                case "Debug":
                    formattedMessage = $"[cyan]{Markup.Escape(prefixText)}[/]";
                    break;
                case "Trace":
                    formattedMessage = $"[blue]{Markup.Escape(prefixText)}[/]";
                    break;
                case "Fatal":
                    formattedMessage = $"[bold underline red]{Markup.Escape(prefixText)}[/]";
                    break;

               
                default:
                    Markup.Escape(logMessage);
                    break;
            }

            
            AnsiConsole.Markup(formattedMessage);
            // Write the log message to the console

            // Reset the console color
            Console.ResetColor();
        }

        private string ConvertBrushToHex(Brush brush)
        {
            if (brush is SolidColorBrush solidColorBrush)
            {
                System.Windows.Media.Color color = solidColorBrush.Color;
                return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
            }
            return "#FFFFFF"; // Default to white if the brush is not a SolidColorBrush
        }

        static string EnsureEndsWithNewline(string input)
        {
            if (!input.EndsWith(Environment.NewLine))
            {
                input += Environment.NewLine;
            }
            return input;
        }
    }
}
