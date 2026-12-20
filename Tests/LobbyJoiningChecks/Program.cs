using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using System.Xml.Serialization;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Structures;
using NexusAPI.Utilities;
using NGController.Configs;
using NGController.Services;
using NGController.SyncComponents;
using NGController.Utils;
using NGController.ViewModels;
using NGController.Views.Pages;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        string output = args.Length > 0 ? Path.GetFullPath(args[0]) : Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(output);
        var serializer = new XmlSerializer(typeof(BaseConfig));
        var oldConfig = (BaseConfig)serializer.Deserialize(new StringReader("<BaseConfig />"))!;
        Check(!oldConfig.StayInLobbyWhenJoining, "Old configs default to automatic transfer");

        string configPath = Path.Combine(output, "NexusControlConfig.cfg");
        using (var stored = SharedPersistent<BaseConfig>.Load(configPath))
        {
            stored.Data.StayInLobbyWhenJoining = true;
            Check(SpinWait.SpinUntil(() => HasValue(configPath, "true"), 5000), "Checked setting automatically saves as true");
        }
        using (var stored = SharedPersistent<BaseConfig>.Load(configPath))
        {
            Check(stored.Data.StayInLobbyWhenJoining, "True reloads after restart");
            stored.Data.StayInLobbyWhenJoining = false;
            Check(SpinWait.SpinUntil(() => HasValue(configPath, "false"), 5000), "Unchecked setting automatically saves as false");
        }
        using (var stored = SharedPersistent<BaseConfig>.Load(configPath))
            Check(!stored.Data.StayInLobbyWhenJoining, "False reloads after restart");

        NetUtils.setProtoClass(new LocalNetUtils());
        var config = new BaseConfig { StayInLobbyWhenJoining = true };
        var configService = CreateConfigService(config, Path.Combine(output, "TestConfig.cfg"));
        // No database service is supplied: checked mode must answer without consulting SQL.
        var handler = new PlayerEvents(null!, null!, configService);
        foreach (byte lobby in new byte[] { 2, 8, 15 })
        {
            var players = new List<PlayerData>
            {
                new PlayerData(100, "Cluster player") { LastServerID = 3 },
                new PlayerData(101, "Standalone player") { LastServerID = 12 },
                new PlayerData(102, "New player") { LastServerID = 0 }
            };
            var request = Msg.CreateMessage(new LobbySyncMessage(players), 0);
            request.fromServer = lobby;
            Check(handler.LobbyRedirect(request).GetAwaiter().GetResult(), $"Lobby {lobby} receives a successful reply without SQL");
            Check(request.GetMessage(out LobbySyncMessage reply) && reply.Data.Count == 3 && reply.Data.All(x => x.LastServerID == 0),
                $"Lobby {lobby} suppresses all automatic redirect destinations");
            Check(players[0].LastServerID == 3 && players[1].LastServerID == 12, "Only the serialized reply is changed");
        }

        var invalid = new Msg { Data = new byte[] { 255 } };
        Check(!handler.LobbyRedirect(invalid).GetAwaiter().GetResult(), "Malformed requests are rejected");
        config.StayInLobbyWhenJoining = false;
        // Use a disconnected service without starting PostgreSQL or other controller services.
        var disconnected = (ControllerSQLService)RuntimeHelpers.GetUninitializedObject(typeof(ControllerSQLService));
        handler = new PlayerEvents(disconnected, null!, configService);
        var normal = Msg.CreateMessage(new LobbySyncMessage(new List<PlayerData> { new PlayerData(100, "Returning player") { LastServerID = 12 } }), 0);
        Check(!handler.LobbyRedirect(normal).GetAwaiter().GetResult(), "Unchecked mode still requires the existing SQL lookup");
        Check(normal.GetMessage(out LobbySyncMessage unchanged) && unchanged.Data[0].LastServerID == 12, "Unchecked mode does not clear the destination");

        var app = new Application();
        app.Resources = (ResourceDictionary)XamlReader.Parse("""
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:ui="http://schemas.lepo.co/wpfui/2022/xaml">
                <ResourceDictionary.MergedDictionaries>
                    <ui:ThemesDictionary Theme="Dark" />
                    <ui:ControlsDictionary />
                </ResourceDictionary.MergedDictionaries>
            </ResourceDictionary>
            """);
        var page = new SettingsPage(new SettingsViewModel(configService), null!, null!, null!);
        page.Width = 1000;
        page.Height = 750;
        page.Measure(new Size(1000, 750));
        page.Arrange(new Rect(0, 0, 1000, 750));
        page.UpdateLayout();
        var checkbox = (CheckBox)page.FindName("StayInLobbyWhenJoiningCheckBox");
        checkbox.IsChecked = true;
        Check(config.StayInLobbyWhenJoining, "Checking the real Settings checkbox updates the config");
        config.StayInLobbyWhenJoining = false;
        Check(checkbox.IsChecked == false, "Changing the config updates the real Settings checkbox");
        checkbox.IsChecked = true;
        page.Background = (Brush)app.Resources["ApplicationBackgroundBrush"];
        // Allow the expanded card's initial layout and animation to settle before rendering.
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
        page.UpdateLayout();
        var bitmap = new RenderTargetBitmap(1000, 750, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(page);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var file = File.Create(Path.Combine(output, "Settings-Lobby-Joining.png")))
            encoder.Save(file);
        Console.WriteLine("All lobby joining checks passed. Live game connections still require a staging server check.");
    }

    // A config service holding the given config, without the real constructor (which creates folders and loads files
    // next to the application).
    private static ControllerConfigService CreateConfigService(BaseConfig config, string path)
    {
        var service = (ControllerConfigService)RuntimeHelpers.GetUninitializedObject(typeof(ControllerConfigService));
        typeof(ControllerConfigService).GetField("_LocalAppConfigs", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(service, new SharedPersistent<BaseConfig>(path, config));
        return service;
    }

    private static bool HasValue(string path, string expected)
    {
        try { return XDocument.Load(path).Root?.Element("StayInLobbyWhenJoining")?.Value == expected; }
        catch (IOException) { return false; }
        catch (System.Xml.XmlException) { return false; }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        Console.WriteLine("PASS: " + message);
    }
}
