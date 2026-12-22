using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NexusAPI.Scripts;
using NexusAPI.Structures;
using NexusAPI.Utilities;
using NLog;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NGController.Logging;
using System.Xml.Serialization;

namespace NGController.Scripts
{
    public class NexusScript : SharedViewModel
    {

        public NexusScript() { }

        private static Logger Log = LogManager.GetCurrentClassLogger();

        //Type of script. This will be used by the class type

        private string _ScriptName;
        public string ScriptName { get => _ScriptName; set => SetValue(ref _ScriptName, value); }


        private string _Description;
        public string Description { get => _Description; set => SetValue(ref _Description, value); }


        private ScriptType _scriptType;
        public ScriptType scriptType { get => _scriptType; set => SetValue(ref _scriptType, value); }



        private DateTime _LastUpdated;
        public DateTime LastUpdated { get => _LastUpdated; set => SetValue(ref _LastUpdated, value); }


        private byte[] _ScriptData;
        public byte[] ScriptData { get => _ScriptData; set => SetValue(ref _ScriptData, value); }


        public string ScriptTypeNames { get => organizeScriptNames(); }


        private string organizeScriptNames()
        {
            string s = "";

            if (scriptType == ScriptType.None)
                return "None";


            foreach (ScriptType flag in Enum.GetValues(typeof(ScriptType)))
            {
                if (flag == ScriptType.None)
                    continue;

                if (scriptType.HasFlag(flag))
                {
                    if (!string.IsNullOrEmpty(s))
                        s += "\n";

                    s += $"{flag}";
                }
            }

            return s;
        }


        [XmlIgnore]
        public string fileContent;

        [XmlIgnore]
        public string filePath;



        public static bool TryLoadScript(string filepath, out NexusScript script)
        {
            script = null;
            if (!File.Exists(filepath))
                return false;


            byte[] data = File.ReadAllBytes(filepath);


            if (data.Length <= 1)
                return false;

            
            script = new NexusScript();
            script.filePath = filepath;
            script.ScriptName = Path.GetFileNameWithoutExtension(filepath);
            script.LastUpdated = File.GetLastWriteTime(filepath).ToUniversalTime();
            script.fileContent = Encoding.UTF8.GetString(data);
            script.ScriptData = data.Compress();

            bool result = script.TryGetScriptType();

            return result;
        }

        private bool TryGetScriptType()
        {
            


            if (string.IsNullOrEmpty(fileContent))
                return false;



            Stopwatch sw = Stopwatch.StartNew();
            // Get the syntax tree for the C# code file
            SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(fileContent);

            // Get the root of the syntax tree
            CompilationUnitSyntax root = syntaxTree.GetCompilationUnitRoot();

            


            // Find the class declaration syntax node in the syntax tree
            var classDeclaration = root.DescendantNodes();



            bool isNexusScript = false;
            foreach(SyntaxNode node in classDeclaration)
            {

                if(node is ClassDeclarationSyntax classsynt)
                {
                    BaseListSyntax classtypes = classsynt.BaseList;
                    if (classtypes == null)
                        continue;

                    isNexusScript = classtypes.Types.FirstOrDefault(x => string.Equals(x.Type.ToString(), "ScriptAPI")) != null;


                    //Filter class summary to friendly view
                    var classComment = classsynt.GetLeadingTrivia().Select(trivia => trivia.GetStructure()).OfType<DocumentationCommentTriviaSyntax>().FirstOrDefault();
                    if(classComment != null )
                    {
                        Description = Regex.Replace(classComment.ToString(), @"</?summary>", "");
                        Description = Regex.Replace(Description, @"///", "").Trim();
                    }
                }


                


                if (node is MethodDeclarationSyntax method)
                {
                    //ValueText holds the method name
                    Log.Info($"{method.Identifier.ValueText}(); - {method.Modifiers.Any(m => m.IsKind(SyntaxKind.OverrideKeyword))}", LogColor.DeepSkyBlue);

                    if(Enum.TryParse<ScriptType>(method.Identifier.ValueText, out ScriptType result))
                    {
                        scriptType |= result;

                    }
                }
            }




            sw.Stop();
            return isNexusScript;
        }

        public override bool Equals(object obj)
        {
            return obj is NexusScript script &&
                   ScriptName == script.ScriptName;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(ScriptName);
        }

        public ScriptData getScriptMessage()
        {
            ScriptData api = new ScriptData();
            api.ScriptName = ScriptName;
            api.CompressedData = ScriptData;
            api.LastUpdate = LastUpdated;

            return api;
        }


        public void UpdateAndSave(string newContent)
        {
            var data = Encoding.UTF8.GetBytes(newContent);
            File.WriteAllBytes(filePath, data);
            this.LastUpdated = DateTime.UtcNow;
            this.filePath = newContent;
            this.ScriptData = data.Compress();
        }




    }


    
}
