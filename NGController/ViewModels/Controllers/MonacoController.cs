// This Source Code Form is subject to the terms of the MIT License.
// If a copy of the MIT was not distributed with this file, You can obtain one at https://opensource.org/licenses/MIT.
// Copyright (C) Leszek Pomianowski and WPF UI Contributors.
// All Rights Reserved.

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Web.WebView2.Wpf;
using System.Threading.Tasks;
using System.Windows;
using Wpf.Ui.Appearance;

namespace NGController.ViewModels.Controllers;

public class MonacoController
{
    private const string EditorContainerSelector = "#root";

    private const string EditorObject = "wpfUiMonacoEditor";

    private volatile WebView2 _webView;



    public enum MonacoLanguage
    {
        Abap,
        Apex,
        Azcli,
        Bat,
        Bicep,
        Cameligo,
        Clojure,
        Coffee,
        Cpp,
        Csharp,
        Csp,
        Css,
        Cypher,
        Dart,
        Dockerfile,
        Ecl,
        Elixir,
        Flow9,
        FreeMarker2,
        Fsharp,
        Go,
        GraphQl,
        Hadnlebars,
        Hcl,
        Html,
        Ini,
        Java,
        JavaScript,
        Julia,
        Kotlin,
        Less,
        Lexon,
        Liquid,
        Lua,
        M3,
        Markdown,
        Mips,
        Msdax,
        MySql,
        ObjectiveC, // Objective-C,
        Pascal,
        PascaliGo,
        Perl,
        Pgsql,
        Php,
        Pla,
        Postiats,
        PowerQuery,
        Powershell,
        ProtoBuf,
        Pug,
        Python,
        Qsharp,
        R,
        Razor,
        Redis,
        Redshift,
        RestructuredText,
        Ruby,
        Rust,
        Sb,
        Scala,
        Scheme,
        Scss,
        Shell,
        Solidity,
        Sophia,
        Sparql,
        Sql,
        St,
        Swift,
        SystemVeriLog,
        Tcl,
        Twig,
        TypeScript,
        Vb,
        Xml,
        Yaml,
    }


    public MonacoController(WebView2 webView)
    {
        _webView = webView;
    }

    public async Task CreateAsync()
    {
        await _webView.ExecuteScriptAsync(
            $$"""
            const {{EditorObject}} = monaco.editor.create(document.querySelector('{{EditorContainerSelector}}'));
            window.onresize = () => {{{EditorObject}}.layout();}
            """
        );
    }

    public async Task SetThemeAsync(ApplicationTheme appApplicationTheme)
    {
        const string uiThemeName = "wpf-ui-app-theme";
        var baseMonacoTheme = appApplicationTheme == ApplicationTheme.Light ? "vs" : "vs-dark";

        // TODO: Parse theme from object

        await _webView.ExecuteScriptAsync(
            $$$"""
            monaco.editor.defineTheme('{{{uiThemeName}}}', {
                base: '{{{baseMonacoTheme}}}',
                inherit: true,
                rules: [{ background: 'FFFFFF00' }],
                colors: {'editor.background': '#FFFFFF00','minimap.background': '#FFFFFF00',}});
            monaco.editor.setTheme('{{{uiThemeName}}}');
            """
        );
    }

    public async Task SetLanguageAsync()
    {
        var languageId = "csharp";

        await _webView.ExecuteScriptAsync(
            "monaco.editor.setModelLanguage(" + EditorObject + $".getModel(), \"{languageId}\");"
        );
    }

    public async Task SetContentAsync(string contents)
    {
        var literalContents = SymbolDisplay.FormatLiteral(contents, false);

        await _webView.ExecuteScriptAsync(EditorObject + $".setValue(\"{literalContents}\");");
    }

    public void DispatchScript(string script)
    {
        if (_webView == null)
            return;

        Application.Current.Dispatcher.InvokeAsync(async () => await _webView!.ExecuteScriptAsync(script));
    }
}
