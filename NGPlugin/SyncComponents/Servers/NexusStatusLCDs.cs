using NexusAPI.Messages;
using NGPlugin.BoundarySystem;
using NGPlugin.Config;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using VRage.Game.GUI.TextPanel;
using VRageMath;
using NGPlugin.SyncComponents.Gameplay;

namespace NGPlugin.SyncComponents.Servers
{
    public class NexusStatusLCDs : SyncBase
    {
        private readonly List<IMyTextPanel> myTextPanels = new List<IMyTextPanel>();
        private readonly OnlineServerSync serverSync;

        public NexusStatusLCDs(OnlineServerSync serverSync)
        {
            this.serverSync = serverSync;
        }

        private sealed class NexusLcdHandler
        {
            public readonly Regex Pattern;
            public readonly Action<IMyTextPanel, string, string, Match> Handler;

            public NexusLcdHandler(string pattern, Action<IMyTextPanel, string, string, Match> handler)
            {
                Pattern = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);
                Handler = handler;
            }
        }

        private List<NexusLcdHandler> _handlers;

        // Regexes mathing panel name for general and sector status LCDs
        private static readonly string SectorsListTagName = Regex.Escape("[") + "Nexus.*?Sectors" + @"(?:\s+\((?:fitall|fit|clip)\))*\s*" + Regex.Escape("]");
        private static readonly string SectorDetailsTagName = Regex.Escape("[") + "Nexus.*?Sector (.*)" + Regex.Escape("]");

        // New: servers list/details LCDs
        private static readonly string ServersListTagName = Regex.Escape("[") + "Nexus.*?Servers" + Regex.Escape("]");
        private static readonly string ServerDetailsTagName = Regex.Escape("[") + "Nexus.*?Server (.*)" + Regex.Escape("]");

        // New: gates list LCD
        private static readonly string GatesListTagName = Regex.Escape("[") + "Nexus.*?Gates" + Regex.Escape("]");

        // New: warps list LCD
        private static readonly string WarpsListTagName = Regex.Escape("[") + "Nexus.*?Warps" + Regex.Escape("]");

        // New: this server status LCD
        private static readonly string ThisServerTagName = Regex.Escape("[") + "Nexus.*?ThisServer" + Regex.Escape("]");

        // New: this sector status LCD
        private static readonly string ThisSectorTagName = Regex.Escape("[") + "Nexus.*?ThisSector" + Regex.Escape("]");

        // New: mypos display (server + sector at LCD's position)
        private static readonly string MyPosTagName = Regex.Escape("[") + "Nexus.*?MyPos" + Regex.Escape("]");

        // New: distance to nearest sector border (from LCD position)
        private static readonly string BorderDistanceTagName = Regex.Escape("[") + "Nexus.*?BorderDist" + Regex.Escape("]");

        public override void Initialize()
        {
            MyEntities.OnEntityCreate += MyEntities_OnEntityAdd;
            MyEntities.OnEntityRemove += MyEntities_OnEntityRemove;
        }

        public override void Started()
        {

            _handlers = new List<NexusLcdHandler>
            {
                new NexusLcdHandler(SectorsListTagName, (lcd, name, nameLower, m) => DrawSectorsList(lcd, nameLower)),
                new NexusLcdHandler(SectorDetailsTagName, (lcd, name, nameLower, m) => DrawSectorDetails(lcd, nameLower, m)),
                new NexusLcdHandler(ServersListTagName, (lcd, name, nameLower, m) => DrawServersList(lcd, nameLower)),
                new NexusLcdHandler(ServerDetailsTagName, (lcd, name, nameLower, m) => DrawServerDetails(lcd, nameLower, m)),
                new NexusLcdHandler(GatesListTagName, (lcd, name, nameLower, m) => DrawGatesList(lcd, nameLower)),
                new NexusLcdHandler(WarpsListTagName, (lcd, name, nameLower, m) => DrawWarpsList(lcd, nameLower)),
                new NexusLcdHandler(ThisServerTagName, (lcd, name, nameLower, m) => DrawThisServer(lcd, nameLower)),
                new NexusLcdHandler(ThisSectorTagName, (lcd, name, nameLower, m) => DrawThisSector(lcd, nameLower)),
                new NexusLcdHandler(MyPosTagName, (lcd, name, nameLower, m) => DrawMyPos(lcd, nameLower)),
                new NexusLcdHandler(BorderDistanceTagName, (lcd, name, nameLower, m) => DrawBorderDistance(lcd, nameLower)),
            };
        }

        private void MyEntities_OnEntityRemove(VRage.Game.Entity.MyEntity obj)
        {
            if (obj is IMyTextPanel textPanel)
            {
                lock (myTextPanels)
                    myTextPanels.Remove(textPanel);
            }
        }

        private void DrawBorderDistance(IMyTextPanel lcd, string _)
        {
            var viewport = GetViewport(lcd);
            SetupLcdForSprites(lcd);

            var thisServer = RegionHandler.ThisServer;
            if (thisServer == null)
            {
                WriteError(lcd, "ThisServer not available yet.");
                return;
            }

            if (lcd is not IMyTerminalBlock tb)
            {
                WriteError(lcd, "BorderDist requires a terminal block LCD.");
                return;
            }

            var pos = tb.GetPosition();
            RegionHandler.GetNearestBorderDirection(pos, out var nearestSector, out var borderDistance);
            var sectorName = nearestSector?.SectorName ?? "Unknown";

            // Border distance is in meters; show km when large
            string distText;
            if (double.IsInfinity(borderDistance) || double.IsNaN(borderDistance))
                distText = "N/A";
            else if (borderDistance >= 1000)
                distText = (borderDistance / 1000d).ToString("0.00") + " km";
            else
                distText = borderDistance.ToString("0") + " m";

            var displayName = string.IsNullOrWhiteSpace(thisServer.Name) ? $"Server {thisServer.ServerID}" : thisServer.Name;

            using (var frame = lcd.DrawFrame())
            {
                var position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.06f) + viewport.Position;
                frame.Add(TextSprite(lcd, "Closest Border", position, Color.White, TextAlignment.CENTER, 1.6f));
                frame.Add(LineSprite(lcd, 0.16f, Color.White));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.30f) + viewport.Position;
                frame.Add(TextSprite(lcd, displayName, position, Color.Cyan, TextAlignment.CENTER, 2.0f, lcd.SurfaceSize.X * 0.9f, fit: true));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.50f) + viewport.Position;
                frame.Add(TextSprite(lcd, sectorName, position, Color.White, TextAlignment.CENTER, 1.8f, lcd.SurfaceSize.X * 0.9f, fit: true));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.68f) + viewport.Position;
                frame.Add(TextSprite(lcd, distText, position, Color.White, TextAlignment.CENTER, 2.4f));
            }
        }

        private void DrawThisServer(IMyTextPanel lcd, string _)
        {
            var viewport = GetViewport(lcd);
            SetupLcdForSprites(lcd);

            var thisServer = RegionHandler.ThisServer;
            if (thisServer == null)
            {
                WriteError(lcd, "ThisServer not available yet.");
                return;
            }

            var serverId = thisServer.ServerID;
            var displayName = string.IsNullOrWhiteSpace(thisServer.Name) ? $"Server {serverId}" : thisServer.Name;

            OnlineServer onlineData = null;
            var isOnline = serverSync != null && serverSync.TryGetServerDetails(serverId, out onlineData);
            if (onlineData == null)
                onlineData = new OnlineServer();

            using (var frame = lcd.DrawFrame())
            {
                var position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.06f) + viewport.Position;
                frame.Add(TextSprite(lcd, "This Server", position, Color.White, TextAlignment.CENTER, 1.6f));
                frame.Add(LineSprite(lcd, 0.16f, Color.White));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.26f) + viewport.Position;
                frame.Add(TextSprite(lcd, displayName, position, Color.Cyan, TextAlignment.CENTER, 2.2f, lcd.SurfaceSize.X * 0.9f, fit: true));
                frame.Add(LineSprite(lcd, 0.38f, Color.White));

                position = new Vector2(lcd.SurfaceSize.X * 0.06f, lcd.SurfaceSize.Y * 0.46f) + viewport.Position;
                frame.Add(TextSprite(lcd, $"ID: {serverId}", position, Color.White, TextAlignment.LEFT, 1.2f));

                position.Y += lcd.SurfaceSize.Y * 0.08f;
                frame.Add(TextSprite(lcd, $"Status: {(isOnline ? "Online" : "Offline")}", position, isOnline ? Color.Green : Color.Red, TextAlignment.LEFT, 1.2f));

                if (isOnline)
                {
                    position.Y += lcd.SurfaceSize.Y * 0.08f;
                    frame.Add(TextSprite(lcd, $"Players: {onlineData.onlinePlayersCount}/{onlineData.maxPlayers}", position, GetPlayersColor(onlineData.onlinePlayersCount, onlineData.maxPlayers), TextAlignment.LEFT, 1.2f));

                    position.Y += lcd.SurfaceSize.Y * 0.08f;
                    frame.Add(TextSprite(lcd, $"SimSpeed: {onlineData.simSpeed:0.00}", position, GetSimSpeedColor(onlineData.simSpeed), TextAlignment.LEFT, 1.2f));

                    position.Y += lcd.SurfaceSize.Y * 0.08f;
                    frame.Add(TextSprite(lcd, $"Grids: {onlineData.totalGrids}", position, Color.White, TextAlignment.LEFT, 1.2f));

                    position.Y += lcd.SurfaceSize.Y * 0.08f;
                    frame.Add(TextSprite(lcd, $"Uptime: {onlineData.upTime}", position, Color.White, TextAlignment.LEFT, 1.2f));
                }
            }
        }

        private void DrawWarpsList(IMyTextPanel lcd, string nameLower)
        {
            var (clipWarpName, _, fitAll) = GetFitOptions(nameLower);

            var viewport = GetViewport(lcd);
            SetupLcdForSprites(lcd);

            using (var frame = lcd.DrawFrame())
            {
                var position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.04f) + viewport.Position;
                frame.Add(TextSprite(lcd, "Nexus warps", position, Color.White, TextAlignment.CENTER, 1.5f));
                frame.Add(LineSprite(lcd, 0.16f, Color.White));

                position = new Vector2(lcd.SurfaceSize.X * 0.04f, lcd.SurfaceSize.Y * 0.20f) + viewport.Position;

                var warps = WarpSync.GetAllWarps() ?? Array.Empty<NexusAPI.ConfigAPI.WarpData>();
                foreach (var warp in warps.OrderBy(w => w.WarpName))
                {
                    var warpName = warp?.WarpName ?? "Warp";

                    var warpNameSprite = TextSprite(lcd, warpName, position, Color.White);
                    var warpNameSpriteSize = lcd.MeasureStringInPixels(new StringBuilder(warpName), "White", 1.0f);

                    if (fitAll || (warpNameSpriteSize.X > lcd.SurfaceSize.X * 0.30f && !clipWarpName))
                    {
                        frame.Add(warpNameSprite);
                        position.Y += lcd.SurfaceSize.Y * 0.06f;
                    }
                    else if (warpNameSpriteSize.X > lcd.SurfaceSize.X * 0.30f && clipWarpName)
                    {
                        using (frame.Clip((int)position.X, (int)position.Y, (int)(lcd.SurfaceSize.X * 0.34f), (int)lcd.SurfaceSize.Y))
                        {
                            frame.Add(warpNameSprite);
                        }
                    }
                    else
                    {
                        frame.Add(warpNameSprite);
                    }

                    var accessText = warp.IsPublic ? "Public" : "Private";
                    var accessColor = warp.IsPublic ? Color.Green : Color.Orange;
                    frame.Add(TextSprite(lcd, accessText, position + new Vector2(lcd.SurfaceSize.X * 0.36f, 0f), accessColor));

                    frame.Add(TextSprite(lcd, warp.CooldownSeconds > 0 ? $"CD:{warp.CooldownSeconds}s" : "CD:0", position + new Vector2(lcd.SurfaceSize.X * 0.70f, 0f), warp.CooldownSeconds > 0 ? Color.Cyan : Color.White));

                    frame.Add(TextSprite(lcd, $"S:{warp.ServerID}", position + new Vector2(lcd.SurfaceSize.X * 0.86f, 0f), Color.White));

                    position.Y += lcd.SurfaceSize.Y * 0.06f;
                }
            }
        }

        private void DrawGatesList(IMyTextPanel lcd, string nameLower)
        {
            var (clipGateName, _, fitAll) = GetFitOptions(nameLower);

            var viewport = GetViewport(lcd);
            SetupLcdForSprites(lcd);

            using (var frame = lcd.DrawFrame())
            {
                var position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.04f) + viewport.Position;
                frame.Add(TextSprite(lcd, "Nexus gates", position, Color.White, TextAlignment.CENTER, 1.5f));
                frame.Add(LineSprite(lcd, 0.16f, Color.White));

                position = new Vector2(lcd.SurfaceSize.X * 0.04f, lcd.SurfaceSize.Y * 0.20f) + viewport.Position;

                var gates = GateSync.OutboundGates ?? new List<GateAPI>();
                foreach (var gate in gates.OrderBy(g => g.GetData()?.Name))
                {
                    var gateData = gate.GetData();
                    var gateName = gateData?.Name ?? "Gate";

                    var gateNameSprite = TextSprite(lcd, gateName, position, Color.White);
                    var gateNameSpriteSize = lcd.MeasureStringInPixels(new StringBuilder(gateName), "White", 1.0f);

                    if (fitAll || (gateNameSpriteSize.X > lcd.SurfaceSize.X * 0.30f && !clipGateName))
                    {
                        frame.Add(gateNameSprite);
                        position.Y += lcd.SurfaceSize.Y * 0.06f;
                    }
                    else if (gateNameSpriteSize.X > lcd.SurfaceSize.X * 0.30f && clipGateName)
                    {
                        using (frame.Clip((int)position.X, (int)position.Y, (int)(lcd.SurfaceSize.X * 0.34f), (int)lcd.SurfaceSize.Y))
                        {
                            frame.Add(gateNameSprite);
                        }
                    }
                    else
                    {
                        frame.Add(gateNameSprite);
                    }

                    var enabled = gateData?.isEnabled ?? true;
                    frame.Add(TextSprite(lcd, enabled ? "Enabled" : "Disabled", position + new Vector2(lcd.SurfaceSize.X * 0.36f, 0f), enabled ? Color.Green : Color.Red));

                    frame.Add(TextSprite(lcd, gate.OneWay ? "OneWay" : "TwoWay", position + new Vector2(lcd.SurfaceSize.X * 0.58f, 0f), gate.OneWay ? Color.Orange : Color.White));

                    frame.Add(TextSprite(lcd, $"{gate.Gate1ServerID}->{gate.Gate2ServerID}", position + new Vector2(lcd.SurfaceSize.X * 0.76f, 0f), Color.Cyan));

                    position.Y += lcd.SurfaceSize.Y * 0.06f;
                }
            }
        }
            
        private void MyEntities_OnEntityAdd(VRage.Game.Entity.MyEntity obj)
        {
            // Fires from parallel world-load threads; never let an exception escape and fail the load.
            try
            {
                if (obj is IMyTextPanel textPanel)
                {
                    lock (myTextPanels)
                        myTextPanels.Add(textPanel);
                }
            }
            catch (Exception ex)
            {
                log.Error(ex, "Failed to register LCD.");
            }
        }

        public override void Update60()
        {
            try
            {
                UpdateAllLCDs();
            }catch(Exception ex)
            {
                //Do nothing/silent catch
                if(Main.Config.debugMode)
                    log.Fatal(ex);
            }
        }

        public void UpdateAllLCDs()
        {
            IMyTextPanel[] panels;
            lock (myTextPanels)
                panels = myTextPanels.ToArray();

            foreach (var lcd in panels)
            {
                if (lcd == null)
                    continue;

                var name = lcd.CustomName ?? string.Empty;
                var nameLower = name.ToLowerInvariant();

                if (nameLower.IndexOf("nexus", StringComparison.Ordinal) < 0)
                    continue;

                if (_handlers == null || _handlers.Count == 0)
                    continue;

                foreach (var handler in _handlers)
                {
                    var match = handler.Pattern.Match(name);
                    if (!match.Success)
                        continue;

                    handler.Handler(lcd, name, nameLower, match);
                    break;
                }
            }
        }

        private static bool TryMatch(string input, string pattern, out Match match)
        {
            match = Regex.Match(input ?? string.Empty, pattern, RegexOptions.IgnoreCase);
            return match.Success;
        }

        private void DrawThisSector(IMyTextPanel lcd, string _)
        {
            var viewport = GetViewport(lcd);
            SetupLcdForSprites(lcd);

            var thisServer = RegionHandler.ThisServer;
            if (thisServer == null)
            {
                WriteError(lcd, "ThisServer not available yet.");
                return;
            }

            // Determine sector by LCD's world position
            var sectorName = "Unknown";
            if (lcd is IMyTerminalBlock tb)
            {
                var pos = tb.GetPosition();
                if (RegionHandler.TryGetSmallestSector(pos, out var node) && node?.Data != null)
                    sectorName = node.Data.SectorName;
            }

            using (var frame = lcd.DrawFrame())
            {
                var position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.06f) + viewport.Position;
                frame.Add(TextSprite(lcd, "This Sector", position, Color.White, TextAlignment.CENTER, 1.6f));
                frame.Add(LineSprite(lcd, 0.16f, Color.White));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.28f) + viewport.Position;
                frame.Add(TextSprite(lcd, sectorName, position, Color.Cyan, TextAlignment.CENTER, 2.2f, lcd.SurfaceSize.X * 0.9f, fit: true));

                frame.Add(LineSprite(lcd, 0.42f, Color.White));

                position = new Vector2(lcd.SurfaceSize.X * 0.06f, lcd.SurfaceSize.Y * 0.55f) + viewport.Position;
                frame.Add(TextSprite(lcd, $"Server: {thisServer.Name}", position, Color.White, TextAlignment.LEFT, 1.2f));
            }
        }

        private void DrawMyPos(IMyTextPanel lcd, string _)
        {
            var viewport = GetViewport(lcd);
            SetupLcdForSprites(lcd);

            var thisServer = RegionHandler.ThisServer;
            if (thisServer == null)
            {
                WriteError(lcd, "ThisServer not available yet.");
                return;
            }

            var sectorName = "Unknown";
            if (lcd is IMyTerminalBlock tb)
            {
                var pos = tb.GetPosition();
                if (RegionHandler.TryGetSmallestSector(pos, out var node) && node?.Data != null)
                    sectorName = node.Data.SectorName;
            }

            var sectorShape = "Unknown";
            if (lcd is IMyTerminalBlock tb2)
            {
                var pos = tb2.GetPosition();
                if (RegionHandler.TryGetSmallestSector(pos, out var node) && node?.Data != null)
                    sectorShape = node.Data.SectorShape.ToString();
            }

            using (var frame = lcd.DrawFrame())
            {
                var position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.06f) + viewport.Position;
                frame.Add(TextSprite(lcd, "Current Position", position, Color.White, TextAlignment.CENTER, 1.6f));
                frame.Add(LineSprite(lcd, 0.16f, Color.White));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.30f) + viewport.Position;
                frame.Add(TextSprite(lcd, thisServer.Name, position, Color.Cyan, TextAlignment.CENTER, 2.0f, lcd.SurfaceSize.X * 0.9f, fit: true));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.50f) + viewport.Position;
                frame.Add(TextSprite(lcd, sectorName, position, Color.White, TextAlignment.CENTER, 1.8f, lcd.SurfaceSize.X * 0.9f, fit: true));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.68f) + viewport.Position;
                frame.Add(TextSprite(lcd, $"[{sectorShape}]", position, Color.Yellow, TextAlignment.CENTER, 2.4f));
            }
        }

        private static (bool clip, bool fit, bool fitAll) GetFitOptions(string customNameLower)
        {
            var clip = true;
            var fit = false;
            var fitAll = false;

            if (customNameLower.Contains("(fitall)"))
            {
                clip = false;
                fitAll = true;
            }
            else if (customNameLower.Contains("(fit)"))
            {
                clip = false;
                fit = true;
            }

            return (clip, fit, fitAll);
        }

        private static RectangleF GetViewport(IMyTextPanel lcd)
        {
            return new RectangleF((lcd.TextureSize - lcd.SurfaceSize) / 2f, lcd.SurfaceSize);
        }

        private static void SetupLcdForSprites(IMyTextPanel lcd)
        {
            lcd.ContentType = ContentType.SCRIPT;
            lcd.Script = "";
            lcd.ScriptBackgroundColor = Color.Black;
            lcd.ScriptForegroundColor = Color.White;
        }

        private void WriteError(IMyTextPanel lcd, string message)
        {
            lcd.ContentType = ContentType.TEXT_AND_IMAGE;
            lcd.Script = "";
            lcd.WriteText(message);
        }

        private static Color GetPlayersColor(int playerCount, int maxPlayers)
        {
            if (maxPlayers <= 0)
                return Color.White;

            if (playerCount < maxPlayers * 0.6)
                return Color.Green;
            if (playerCount < maxPlayers * 0.8)
                return Color.Orange;
            return Color.Red;
        }

        private static Color GetSimSpeedColor(double simSpeed)
        {
            if (simSpeed == 1.0)
                return Color.Green;
            if (simSpeed > 0.8)
                return Color.Orange;
            return Color.Red;
        }

        private void DrawSectorsList(IMyTextPanel lcd, string nameLower)
        {
            var (clipSectorName, _, fitAll) = GetFitOptions(nameLower);

            var viewport = GetViewport(lcd);
            SetupLcdForSprites(lcd);

            using (var frame = lcd.DrawFrame())
            {
                var position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.04f) + viewport.Position;
                frame.Add(TextSprite(lcd, "Nexus sectors", position, Color.White, TextAlignment.CENTER, 1.5f));
                frame.Add(LineSprite(lcd, 0.16f, Color.White));

                position = new Vector2(lcd.SurfaceSize.X * 0.04f, lcd.SurfaceSize.Y * 0.20f) + viewport.Position;

                // Use configured servers so non-sectored and offline servers remain visible.
                foreach (var configServer in RegionHandler.serverAPIs ?? new List<ServerAPI>())
                {
                    OnlineServer onlineServer = null;
                    var isOnline = serverSync != null && serverSync.TryGetServerDetails(configServer.ServerID, out onlineServer);
                    var serverName = string.IsNullOrWhiteSpace(configServer.Name) ? $"Server {configServer.ServerID}" : configServer.Name;

                    var sectorNameSprite = TextSprite(lcd, serverName, position, Color.White);
                    var sectorNameSpriteSize = lcd.MeasureStringInPixels(new StringBuilder(serverName), "White", 1.0f);

                    if (fitAll || (sectorNameSpriteSize.X > lcd.SurfaceSize.X * 0.26f && !clipSectorName))
                    {
                        frame.Add(sectorNameSprite);
                        position.Y += lcd.SurfaceSize.Y * 0.06f;
                    }
                    else if (sectorNameSpriteSize.X > lcd.SurfaceSize.X * 0.26f && clipSectorName)
                    {
                        using (frame.Clip((int)position.X, (int)position.Y, (int)(lcd.SurfaceSize.X * 0.30f), (int)lcd.SurfaceSize.Y))
                        {
                            frame.Add(sectorNameSprite);
                        }
                    }
                    else
                    {
                        frame.Add(sectorNameSprite);
                    }

                    frame.Add(TextSprite(lcd, (isOnline ? "Online" : "Offline"), position + new Vector2(lcd.SurfaceSize.X * 0.33f, 0f), (isOnline ? Color.Green : Color.Red)));

                    if (isOnline)
                    {
                        frame.Add(TextSprite(lcd, "P:", position + new Vector2(lcd.SurfaceSize.X * 0.505f, 0f), Color.White));
                        var playerCount = onlineServer.onlinePlayersCount;
                        frame.Add(TextSprite(lcd, playerCount + "/" + onlineServer.maxPlayers, position + new Vector2(lcd.SurfaceSize.X * 0.56f, 0f), GetPlayersColor(playerCount, onlineServer.maxPlayers)));

                        frame.Add(TextSprite(lcd, "SS:", position + new Vector2(lcd.SurfaceSize.X * 0.73f, 0f), Color.White));
                        frame.Add(TextSprite(lcd, onlineServer.simSpeed.ToString("0.00"), position + new Vector2(lcd.SurfaceSize.X * 0.82f, 0f), GetSimSpeedColor(onlineServer.simSpeed)));
                    }

                    position.Y += lcd.SurfaceSize.Y * 0.06f;
                }
            }
        }

        private void DrawSectorDetails(IMyTextPanel lcd, string nameLower, Match match)
        {
            if (!ushort.TryParse(match.Groups[1].Value, out ushort sectorID))
            {
                WriteError(lcd, $"Can't find sector {match.Groups[1].Value}. Please use sectorID!");
                return;
            }

            var sector = RegionHandler.sectorAPIs.FirstOrDefault(x => x.SectorID == sectorID);
            if (sector == null)
            {
                WriteError(lcd, $"Can't find sector of id {sectorID} ");
                return;
            }

            var (clipSectorName, fitSectorName, _) = GetFitOptions(nameLower);

            var viewport = GetViewport(lcd);
            SetupLcdForSprites(lcd);

            using (var frame = lcd.DrawFrame())
            {
                var position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.08f) + viewport.Position;
                frame.Add(TextSprite(lcd, "Sector", position, Color.White, TextAlignment.CENTER, 1.5f));
                frame.Add(LineSprite(lcd, 0.25f, Color.Cyan));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.25f) + viewport.Position;
                var sectorNameSprite = TextSprite(lcd, sector.SectorName, position, Color.Cyan, TextAlignment.CENTER, 2.5f, (float)(lcd.SurfaceSize.X * 0.9), fitSectorName);
                if (clipSectorName)
                {
                    using (frame.Clip((int)(lcd.SurfaceSize.X * 0.05f), (int)position.Y, (int)(lcd.SurfaceSize.X * 0.90f), (int)lcd.SurfaceSize.Y))
                    {
                        frame.Add(sectorNameSprite);
                    }
                }
                else
                {
                    frame.Add(sectorNameSprite);
                }

                frame.Add(LineSprite(lcd, 0.4f, Color.Cyan));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.45f) + viewport.Position;
                frame.Add(TextSprite(lcd, "is", position, Color.White, TextAlignment.CENTER, 1.5f));

                bool online = serverSync.TryGetOnlineServer(sector.OnServerID, out OnlineServer serverData);
                frame.Add(LineSprite(lcd, 0.6f, (online ? Color.Green : Color.Red)));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.6f) + viewport.Position;
                frame.Add(TextSprite(lcd, (online ? "Online" : "Offline"), position, (online ? Color.Green : Color.Red), TextAlignment.CENTER, 2.5f));
                frame.Add(LineSprite(lcd, 0.75f, (online ? Color.Green : Color.Red)));

                if (online)
                {
                    position = new Vector2(lcd.SurfaceSize.X * 0.04f, lcd.SurfaceSize.Y * 0.88f) + viewport.Position;
                    frame.Add(TextSprite(lcd, "Players:", position, Color.White, TextAlignment.LEFT, 1.5f));

                    var playerCount = serverData.onlinePlayersCount;
                    var playerColor = GetPlayersColor(playerCount, serverData.maxPlayers);
                    position = new Vector2(lcd.SurfaceSize.X * 0.34f, lcd.SurfaceSize.Y * 0.88f) + viewport.Position;
                    frame.Add(TextSprite(lcd, playerCount + "/" + serverData.maxPlayers, position, playerColor, TextAlignment.LEFT, 1.5f));

                    position = new Vector2(lcd.SurfaceSize.X * 0.66f, lcd.SurfaceSize.Y * 0.88f) + viewport.Position;
                    frame.Add(TextSprite(lcd, "SS:", position, Color.White, TextAlignment.LEFT, 1.5f));

                    var simSpeedColor = GetSimSpeedColor(serverData.simSpeed);
                    position = new Vector2(lcd.SurfaceSize.X * 0.8f, lcd.SurfaceSize.Y * 0.88f) + viewport.Position;
                    frame.Add(TextSprite(lcd, serverData.simSpeed.ToString("0.00"), position, simSpeedColor, TextAlignment.LEFT, 1.5f));
                }
            }
        }

        private void DrawServersList(IMyTextPanel lcd, string nameLower)
        {
            var (clipServerName, _, fitAll) = GetFitOptions(nameLower);

            var viewport = GetViewport(lcd);
            SetupLcdForSprites(lcd);

            using (var frame = lcd.DrawFrame())
            {
                var position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.04f) + viewport.Position;
                frame.Add(TextSprite(lcd, "Nexus servers", position, Color.White, TextAlignment.CENTER, 1.5f));
                frame.Add(LineSprite(lcd, 0.16f, Color.White));

                position = new Vector2(lcd.SurfaceSize.X * 0.04f, lcd.SurfaceSize.Y * 0.20f) + viewport.Position;

                var onlineServers = OnlineServerSync.onlineServers ?? new List<OnlineServer>();
                var allServers = RegionHandler.serverAPIs ?? new List<ServerAPI>();

                foreach (var configServer in allServers.OrderBy(s => s.Name))
                {
                    var onlineServer = onlineServers.FirstOrDefault(os => os.ServerId == configServer.ServerID);
                    var isOnline = onlineServer != null;

                    var serverName = configServer.Name;
                    var serverNameSprite = TextSprite(lcd, serverName, position, Color.White);
                    var serverNameSpriteSize = lcd.MeasureStringInPixels(new StringBuilder(serverName), "White", 1.0f);

                    if (fitAll || (serverNameSpriteSize.X > lcd.SurfaceSize.X * 0.26f && !clipServerName))
                    {
                        frame.Add(serverNameSprite);
                        position.Y += lcd.SurfaceSize.Y * 0.06f;
                    }
                    else if (serverNameSpriteSize.X > lcd.SurfaceSize.X * 0.26f && clipServerName)
                    {
                        using (frame.Clip((int)position.X, (int)position.Y, (int)(lcd.SurfaceSize.X * 0.30f), (int)lcd.SurfaceSize.Y))
                        {
                            frame.Add(serverNameSprite);
                        }
                    }
                    else
                    {
                        frame.Add(serverNameSprite);
                    }

                    frame.Add(TextSprite(lcd, (isOnline ? "Online" : "Offline"), position + new Vector2(lcd.SurfaceSize.X * 0.33f, 0f), (isOnline ? Color.Green : Color.Red)));

                    if (isOnline)
                    {
                        frame.Add(TextSprite(lcd, "P:", position + new Vector2(lcd.SurfaceSize.X * 0.505f, 0f), Color.White));
                        var playerCount = onlineServer.onlinePlayersCount;
                        frame.Add(TextSprite(lcd, playerCount + "/" + onlineServer.maxPlayers, position + new Vector2(lcd.SurfaceSize.X * 0.56f, 0f), GetPlayersColor(playerCount, onlineServer.maxPlayers)));

                        frame.Add(TextSprite(lcd, "SS:", position + new Vector2(lcd.SurfaceSize.X * 0.73f, 0f), Color.White));
                        frame.Add(TextSprite(lcd, onlineServer.simSpeed.ToString("0.00"), position + new Vector2(lcd.SurfaceSize.X * 0.82f, 0f), GetSimSpeedColor(onlineServer.simSpeed)));
                    }

                    position.Y += lcd.SurfaceSize.Y * 0.06f;
                }
            }
        }

        private void DrawServerDetails(IMyTextPanel lcd, string nameLower, Match match)
        {
            var serverToken = (match.Groups[1].Value ?? string.Empty).Trim();
            if (serverToken.Length == 0)
            {
                WriteError(lcd, "Can't find server. Please provide serverID or server name.");
                return;
            }

            OnlineServer serverData;
            ServerAPI configuredServer = null;
            var found = false;

            if (ushort.TryParse(serverToken, out ushort serverId))
            {
                found = serverSync.TryGetOnlineServer((byte)serverId, out serverData);
                configuredServer = RegionHandler.serverAPIs.FirstOrDefault(s => s.ServerID == (byte)serverId);
            }
            else
            {
                var servers = OnlineServerSync.onlineServers ?? new List<OnlineServer>();
                serverData = servers.FirstOrDefault(s => string.Equals(s.displayName, serverToken, StringComparison.OrdinalIgnoreCase));
                found = serverData != null;
                if (found)
                    configuredServer = RegionHandler.serverAPIs.FirstOrDefault(s => s.ServerID == serverData.ServerId);
                else
                    configuredServer = RegionHandler.serverAPIs.FirstOrDefault(s => string.Equals(s.Name, serverToken, StringComparison.OrdinalIgnoreCase));
            }

            if (!found && configuredServer == null)
            {
                WriteError(lcd, $"Can't find server '{serverToken}'.");
                return;
            }

            var (clipServerName, fitServerName, _) = GetFitOptions(nameLower);

            var viewport = GetViewport(lcd);
            SetupLcdForSprites(lcd);

            using (var frame = lcd.DrawFrame())
            {
                var position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.08f) + viewport.Position;
                frame.Add(TextSprite(lcd, "Server", position, Color.White, TextAlignment.CENTER, 1.5f));
                frame.Add(LineSprite(lcd, 0.25f, Color.Cyan));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.25f) + viewport.Position;
                var displayName = found ? (string.IsNullOrWhiteSpace(serverData.displayName) ? serverData.ServerId.ToString() : serverData.displayName) 
                                         : (configuredServer != null ? configuredServer.Name : "Unknown");
                var serverNameSprite = TextSprite(lcd, displayName, position, Color.Cyan, TextAlignment.CENTER, 2.5f, (float)(lcd.SurfaceSize.X * 0.9), fitServerName);
                if (clipServerName)
                {
                    using (frame.Clip((int)(lcd.SurfaceSize.X * 0.05f), (int)position.Y, (int)(lcd.SurfaceSize.X * 0.90f), (int)lcd.SurfaceSize.Y))
                    {
                        frame.Add(serverNameSprite);
                    }
                }
                else
                {
                    frame.Add(serverNameSprite);
                }

                frame.Add(LineSprite(lcd, 0.4f, Color.Cyan));

                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.45f) + viewport.Position;
                frame.Add(TextSprite(lcd, "is", position, Color.White, TextAlignment.CENTER, 1.5f));

                bool isOnline = found && serverData != null;
                var statusColor = isOnline ? Color.Green : Color.Red;
                position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.6f) + viewport.Position;
                frame.Add(LineSprite(lcd, 0.6f, statusColor));
                frame.Add(TextSprite(lcd, (isOnline ? "Online" : "Offline"), position, statusColor, TextAlignment.CENTER, 2.5f));
                frame.Add(LineSprite(lcd, 0.75f, statusColor));

                if (isOnline)
                {
                    position = new Vector2(lcd.SurfaceSize.X * 0.04f, lcd.SurfaceSize.Y * 0.88f) + viewport.Position;
                    frame.Add(TextSprite(lcd, "Players:", position, Color.White, TextAlignment.LEFT, 1.5f));
                    var playerCount = serverData.onlinePlayersCount;
                    var playerColor = GetPlayersColor(playerCount, serverData.maxPlayers);
                    position = new Vector2(lcd.SurfaceSize.X * 0.34f, lcd.SurfaceSize.Y * 0.88f) + viewport.Position;
                    frame.Add(TextSprite(lcd, playerCount + "/" + serverData.maxPlayers, position, playerColor, TextAlignment.LEFT, 1.5f));

                    position = new Vector2(lcd.SurfaceSize.X * 0.66f, lcd.SurfaceSize.Y * 0.88f) + viewport.Position;
                    frame.Add(TextSprite(lcd, "SS:", position, Color.White, TextAlignment.LEFT, 1.5f));
                    var simSpeedColor = GetSimSpeedColor(serverData.simSpeed);
                    position = new Vector2(lcd.SurfaceSize.X * 0.8f, lcd.SurfaceSize.Y * 0.88f) + viewport.Position;
                    frame.Add(TextSprite(lcd, serverData.simSpeed.ToString("0.00"), position, simSpeedColor, TextAlignment.LEFT, 1.5f));
                }
                else if (configuredServer != null)
                {
                    position = new Vector2(lcd.SurfaceSize.X / 2f, lcd.SurfaceSize.Y * 0.85f) + viewport.Position;
                    frame.Add(TextSprite(lcd, "(Configured)", position, Color.Yellow, TextAlignment.CENTER, 1.2f));
                }
            }
        }

        // Returns text sprite
        private MySprite TextSprite(IMyTextPanel lcd, string text, Vector2 position, Color color, TextAlignment alignment = TextAlignment.LEFT, float scale = 1.0f, float maxWidth = -1.0f, bool fit = false)
        {

            // Builder
            var stringBuilder = new StringBuilder();

            // Sprite's width
            var spriteSize = lcd.MeasureStringInPixels(stringBuilder.Append(text), "White", scale);

            // While scaling, we need to shift sprite a little bit down to keep it centered vertically
            var yShift = 0.0f;

            // If max width is set and sprite is wider
            if (maxWidth > 0 && spriteSize.X > maxWidth)
            {
                // If scaling is enabled
                if (fit)
                {
                    // Calculate how much to shoft scaled down sptite down
                    yShift = (1 - (maxWidth / spriteSize.X)) * spriteSize.Y / 2;
                    // Calculate scale
                    scale *= maxWidth / spriteSize.X;
                    // Render sprite again using this scale
                    spriteSize = lcd.MeasureStringInPixels(stringBuilder.Append(text), "White", scale);
                }
                // Else scaling is disabled
                else
                {
                    // Just remember sprite size
                    spriteSize = new Vector2(spriteSize.X - maxWidth, 0f);
                    // And change alignemnt to "LEFT" (we'll put this sprite starting from the left and the rest will simply go offscreen)
                    alignment = TextAlignment.LEFT;
                }
            }

            // Sprite position shift (for alignment) based on above cases
            Vector2 alignmentShift;
            if (alignment == TextAlignment.LEFT)
                alignmentShift = new Vector2(spriteSize.X / 2f, yShift);
            else if (alignment == TextAlignment.CENTER)
                alignmentShift = new Vector2(0f, yShift);
            else // TextAlignment.RIGHT
                alignmentShift = new Vector2(-spriteSize.X / 2f, yShift);

            // Create sprite...
            var sprite = new MySprite()
            {
                Type = SpriteType.TEXT,
                Data = text,
                Position = position + alignmentShift,
                RotationOrScale = scale,
                Color = color,
                Alignment = TextAlignment.CENTER,
                FontId = "White",
            };

            // and return it
            return sprite;
        }

        // Returns's line sprote (separator)
        private MySprite LineSprite(IMyTextPanel lcd, float height, Color color)
        {

            // We'll use thin rectangle as a line
            var rectangle = new RectangleF(lcd.SurfaceSize.X * 0.04f, lcd.SurfaceSize.Y * height, lcd.SurfaceSize.Y * 0.92f, lcd.SurfaceSize.X / 200f);

            // Create sprite...
            var sprite = new MySprite()
            {
                Type = SpriteType.TEXTURE,
                Data = "SquareSimple",
                Position = rectangle.Position,
                Size = rectangle.Size,
                Color = color,
            };

            // and return it
            return sprite;
        }
    }
}
