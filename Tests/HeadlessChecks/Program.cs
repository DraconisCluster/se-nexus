using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml.Serialization;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Structures;
using NexusAPI.Utilities;
using NGController.Configs;
using NGController.Utils;

// Runs the headless controller as its own process and talks to it over the network the way a game server does.
//   HeadlessChecks                          starts a controller on free ports with a temporary data folder
//   HeadlessChecks <host> <sub> <pub>       only checks an already running controller, such as the Docker container
internal static class Program
{
    private const byte ServerId = 7;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private static async Task<int> Main(string[] args)
    {
        try
        {
            if (args.Length == 3)
                await CheckNetwork(args[0], ushort.Parse(args[1]), ushort.Parse(args[2]), null);
            else
                await CheckLocalController();

            Console.WriteLine("All headless checks passed. Discord and live game servers still need a staging check.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FAIL: " + ex.Message);
            return 1;
        }
        finally
        {
            // The network threads would otherwise keep the process open
            _ = Task.Delay(1000).ContinueWith(_ => Environment.Exit(Environment.ExitCode));
        }
    }

    private static async Task CheckLocalController()
    {
        string data = Directory.CreateTempSubdirectory("nexus-headless-").FullName;
        ushort sub = FreePort(), pub = FreePort();

        var config = new BaseConfig { SubSyncPort = sub, PubSyncPort = pub };
        config.ConfiguredServers.Add(new Server { ServerID = ServerId, Name = "Headless check" });
        config.ConfiguredSettings.Add(new ServerConfigGroup { ID = 1 });
        Directory.CreateDirectory(Path.Combine(data, "Configs"));
        string configFile = Path.Combine(data, "Configs", "NexusControlConfig.cfg");
        using (FileStream file = File.Create(configFile))
            new XmlSerializer(typeof(BaseConfig)).Serialize(file, config);

        // Port 1 refuses at once: the controller must run without a database
        var environment = new Dictionary<string, string> { ["NEXUS_SQL_HOST"] = "127.0.0.1", ["NEXUS_SQL_PORT"] = "1" };
        using Process controller = StartController(data, environment, out StringBuilder output);
        try
        {
            await CheckNetwork("127.0.0.1", sub, pub, data);
            Check(File.ReadAllText(configFile).Contains("<SQLPort>1</SQLPort>"), "Database settings from the environment reach the config file");
            Check(Directory.GetFiles(Path.Combine(data, "Logs"), "Nexus-*.log").Length == 1, "The log file is in the data folder");

            using Process second = StartController(data, environment, out _);
            Check(second.WaitForExit(Timeout) && second.ExitCode == 1, "A second controller on the same data folder refuses to start");

            if (!OperatingSystem.IsWindows())
            {
                kill(controller.Id, 15);
                Check(controller.WaitForExit(TimeSpan.FromSeconds(9)) && controller.ExitCode == 0, "SIGTERM stops the controller cleanly, within the 10 seconds Docker allows");
            }

            Directory.Delete(data, true);
        }
        catch
        {
            lock (output)
                Console.Error.WriteLine(output);
            throw;
        }
        finally
        {
            if (!controller.HasExited)
                controller.Kill();
        }
    }

    private static async Task CheckNetwork(string host, ushort sub, ushort pub, string? data)
    {
        await WaitForPort(host, sub);

        NetUtils.setProtoClass(new LocalNetUtils());
        var subscriber = new NetSubscriber(host, sub, ServerId);
        var publisher = new NetPublisher(host, sub, pub, ServerId);
        _ = new NetRequestReply(subscriber, publisher, ServerId);

        var sun = new TaskCompletionSource<SunRotationMessage>();
        var seen = new TaskCompletionSource<HeartBeatRequest>();
        NetSubscriber.TrySubscribe(MessageType.SunRotationSync, m => { if (m.GetMessage(out SunRotationMessage s)) sun.TrySetResult(s); });
        NetSubscriber.TrySubscribe(MessageType.HeartBeatRequest, m =>
        {
            if (m.fromServer == 1 && m.GetMessage(out HeartBeatRequest beat) && beat.onlineServers.Any(x => x.ServerId == ServerId))
                seen.TrySetResult(beat);
        });

        await sun.Task.WaitAsync(Timeout);
        Check(true, "The controller broadcasts the sun position");

        ConfigRequest? configs = await new ConfigRequest().DirectSendToController(DirectMsgType.ConfigsRequest, (m, ok) => ok && m.GetMessage(out ConfigRequest r) ? r : null);
        Check(configs != null, "A server receives its configs");
        if (data != null)
            Check(configs!._serverAPIs.Single().ServerID == ServerId, "The configs hold the server from the config file");

        using (var beats = new System.Timers.Timer(500))
        {
            beats.Elapsed += (_, _) => new OnlineServer { ServerId = ServerId, displayName = "Headless check", status = ServerStatus.Running }.Publish(MessageType.HeartBeatRequest, 1);
            beats.Start();
            await seen.Task.WaitAsync(Timeout);
        }
        Check(true, "The controller lists the server as online after its heartbeats");

        // Only on a temporary data folder: this would replace a real controller's world save
        if (data == null)
            return;

        byte[] world = Encoding.UTF8.GetBytes("<world />");
        new ServerSaveStructure { SaveData = world.Compress() }.Publish(MessageType.SavePublished, 1);
        string save = Path.Combine(data, "WorldSaves", "sandbox.sbc");
        Check(SpinWait.SpinUntil(() => SameContent(save, world), Timeout), "A published world save is written to disk");

        ServerSaveStructure? loaded = await new ServerSaveStructure { RequestingSave = true }.DirectSendToController(DirectMsgType.SaveRequest, (m, ok) => ok && m.GetMessage(out ServerSaveStructure r) ? r : null);
        Check(loaded?.SaveData != null && loaded.SaveData.SequenceEqual(world.Compress()), "The save is sent back on request");
    }

    private static Process StartController(string data, Dictionary<string, string> environment, out StringBuilder output)
    {
        string dll = typeof(BaseConfig).Assembly.Location;
        string dotnet = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
        var start = new ProcessStartInfo(dotnet) { RedirectStandardOutput = true, RedirectStandardError = true };
        // The controller DLL is copied here without its own runtimeconfig; it needs the same runtime as these checks
        start.ArgumentList.Add("exec");
        start.ArgumentList.Add("--roll-forward");
        start.ArgumentList.Add("Major");
        start.ArgumentList.Add("--runtimeconfig");
        start.ArgumentList.Add(Path.ChangeExtension(typeof(Program).Assembly.Location, "runtimeconfig.json"));
        start.ArgumentList.Add("--depsfile");
        start.ArgumentList.Add(Path.ChangeExtension(typeof(Program).Assembly.Location, "deps.json"));
        start.ArgumentList.Add(dll);
        start.Environment["NEXUS_DATA_DIR"] = data;
        foreach (var pair in environment)
            start.Environment[pair.Key] = pair.Value;

        var text = output = new StringBuilder();
        Process process = Process.Start(start)!;
        DataReceivedEventHandler append = (_, e) => { lock (text) text.AppendLine(e.Data); };
        process.OutputDataReceived += append;
        process.ErrorDataReceived += append;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private static async Task WaitForPort(string host, ushort port)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                using var client = new TcpClient();
                await client.ConnectAsync(host, port);
                return;
            }
            catch (SocketException) when (watch.Elapsed < Timeout)
            {
                await Task.Delay(200);
            }
        }
    }

    private static ushort FreePort()
    {
        var listener = new TcpListener(IPAddress.Any, 0);
        listener.Start();
        ushort port = (ushort)((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static bool SameContent(string path, byte[] expected)
    {
        try { return File.ReadAllBytes(path).SequenceEqual(expected); }
        catch (IOException) { return false; }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        Console.WriteLine("PASS: " + message);
    }

    [DllImport("libc", SetLastError = true)]
    private static extern int kill(int pid, int signal);
}
