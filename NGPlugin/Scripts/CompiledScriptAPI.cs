using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NexusAPI.Utilities;
using System.Reflection;
using System.IO;
using Microsoft.CodeAnalysis.Emit;
using NLog;
using NexusAPI.Scripts;
using System.Collections.Immutable;

namespace NGPlugin.Scripts
{
    public class CompiledScriptAPI
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private ScriptData _data;

        public CompiledScriptAPI(ScriptData data)
        {
            _data = data;
        }

        private SyntaxTree SyntaxCode { get; set; }
        private Type ScriptType { get; set; }

        public ScriptAPI CompiledObject;

        public bool isCompiled { get; set; } = false;
        public bool failedToCompile { get; set; } = false;
        public string scriptError { get; set; } = "";


        public bool NeedsUpdate { get; private set; }


        public CompiledScriptAPI() { }



        public bool Compile(MetadataReference[] references)
        {
            try
            {
                string data = Encoding.UTF8.GetString(_data.CompressedData.Decompress());
                CSharpCompilationOptions option = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, false, null, null, null, null, OptimizationLevel.Debug, false, false, null, null, default(ImmutableArray<byte>), null, Platform.AnyCpu, ReportDiagnostic.Default, 4, null, true, false, null, null, null, null, null, false, MetadataImportOptions.Public);
                SyntaxCode = CSharpSyntaxTree.ParseText(data);
                CSharpCompilation compilation = CSharpCompilation.Create(
                  Path.GetRandomFileName(),
                  syntaxTrees: new[] { SyntaxCode },
                  references: references,
                  options: option);

                Assembly CompiledAssembly = null;
                using (var ms = new MemoryStream())
                {
                    // write IL code into memory
                    EmitResult result = compilation.Emit(ms);
 
                    if (!result.Success)
                    {
                        // handle exceptions
                        IEnumerable<Diagnostic> failures = result.Diagnostics.Where(diagnostic =>
                            diagnostic.IsWarningAsError ||
                            diagnostic.Severity == DiagnosticSeverity.Error);


                        foreach (Diagnostic diagnostic in failures)
                        {
                            Log.Error("{0}: {1} {2}", diagnostic.Id, diagnostic.GetMessage(), diagnostic.Location.GetLineSpan().StartLinePosition);
                        }


                        Log.Fatal($"Couldnt compile script {_data.ScriptName}!");
                        return false;
                    }
                    else
                    {
                        // load this 'virtual' DLL so that we can use
                        ms.Seek(0, SeekOrigin.Begin);
                        CompiledAssembly = Assembly.Load(ms.ToArray());
                    }
                }


                if (CompiledAssembly == null)
                {
                    Log.Error("Assembly is null");
                    return false;
                }


                ScriptType = CompiledAssembly.GetTypes().FirstOrDefault(x => x.BaseType == typeof(ScriptAPI));




                if (ScriptType == null)
                {
                    Log.Fatal($"Cannot create instance of script {_data.ScriptName}");
                    return false;
                }


                CompiledObject = (ScriptAPI)Activator.CreateInstance(ScriptType);
                isCompiled = true;
                NeedsUpdate = false;
                return true;

            }catch(Exception ex)
            {
                Log.Fatal(ex);
                return false;
            }
        }

        public void Update(ScriptData scriptInfo)
        {
            if (_data.LastUpdate < scriptInfo.LastUpdate)
            {
                _data.CompressedData = scriptInfo.CompressedData;
                _data.ScriptName = scriptInfo.ScriptName;
                NeedsUpdate = true;
                _data.LastUpdate = scriptInfo.LastUpdate;
            }
        }
    }
}
