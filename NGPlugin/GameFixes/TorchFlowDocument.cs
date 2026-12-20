using HarmonyLib;
using NLog;
using NLog.Layouts;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Media;
using Torch.Managers.PatchManager;
using Torch.Server;

namespace NGPlugin.GameFixes
{
    public class TorchFlowDocument
    {
        private static FieldInfo DocumentParagraph;
        private static SimpleLayout prefixLayout;
        private static SimpleLayout postfixLayout;
        private static FieldInfo LogLevelColorsField;
        private static SimpleLayout combinedLayout;

        public void Patch(PatchManager patcher)
        {
            string prefix = "${time} ${pad:padding=-9:inner=[${level:uppercase=true}]}";
            string postfix = "${logger:shortName=true}: ${message:withException=true}\n";

            DocumentParagraph = AccessTools.Field(typeof(FlowDocumentTarget), "_paragraph");
            LogLevelColorsField = AccessTools.Field(typeof(FlowDocumentTarget), "LogLevelColors");

            prefixLayout = new SimpleLayout(prefix);
            postfixLayout = new SimpleLayout(postfix);
            var ptx = patcher.AcquireContext();


            var harmony = new Harmony("NexusPatches");
            var original = AccessTools.Method(typeof(FlowDocumentTarget), "Write", new Type[] { typeof(LogEventInfo) });
            var prefixmethod = new HarmonyMethod(AccessTools.Method(typeof(TorchFlowDocument), nameof(WriteLog)));

            harmony.Patch(original, prefix: prefixmethod);


            //This is my method
            Debug.WriteLine("Finished Patching TorchFlow");
        }


        private static bool WriteLog(FlowDocumentTarget __instance, LogEventInfo logEvent)
        {
            if (!TryGetColor(logEvent, out Brush postfixColor))
                return true;



            __instance.Document.Dispatcher?.BeginInvoke((Action)(() => Update(__instance, logEvent, postfixColor)));
            //If we have a color we need to return false to skip the original method
            return false;
        }

        private static bool TryGetColor(LogEventInfo logEvent, out Brush color)
        {
            if (logEvent.Parameters != null && logEvent.Parameters.Length > 0)
            {
                object firstArg = logEvent.Parameters[0];
                if (firstArg is Color logColor)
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

        public static void Update(FlowDocumentTarget doc, LogEventInfo logEvent, Brush postfixColor)
        {
            Paragraph paragraph = (Paragraph)DocumentParagraph.GetValue(doc);
            Dictionary<LogLevel, SolidColorBrush> LogLevelColors = (Dictionary<LogLevel, SolidColorBrush>)LogLevelColorsField.GetValue(doc);
            string prefixText;

            // Render the log as one inline if the color has not been customized


            
            prefixText = prefixLayout.Render(logEvent);

            Run prefix = new Run(prefixText)
            {
                Foreground = LogLevelColors[logEvent.Level],
                FontSize = doc.Document.FontSize,
                FontFamily = doc.Document.FontFamily,
            };

            InlineCollection inlines = paragraph.Inlines;
            inlines.Add(prefix);


            Run postfix = new Run(postfixLayout.Render(logEvent))
            {
                Foreground = postfixColor,
                FontSize = doc.Document.FontSize,
                FontFamily = doc.Document.FontFamily,
            };
            inlines.Add(postfix);


            // A massive paragraph slows the UI down
            if (inlines.Count > 500)
            {
                // Delete inlines until a newline character is reached
                for (int i = 0; i < inlines.Count; i++)
                {
                    Inline topInline = inlines.FirstInline;
                    inlines.Remove(topInline);
                    if (topInline is Run run && (run.Text.EndsWith("\n") || run.Text.EndsWith("\r")))
                        break;
                }
            }

        }



    }
}
