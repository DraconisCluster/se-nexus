using NGPlugin.BoundarySystem.Sectors;
using Sandbox.Game.World;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using VRage.Utils;
using NGPlugin.Utilities;
using Sandbox.Game;

namespace NGPlugin.Structures
{
    public class QuestLog
    {
        private ushort displayTime = 60;
        private ushort joinTime = 120;


        private readonly ulong steamID;
        private SectorAPI sector;
        private bool isSectorInfo = false;


        private long playerIdentity;
        private string playerDisplayName;

        private string Title;
        private List<string> details = new List<string>();

        private bool isVisible = false;
        private ushort currentTimer = 0;

        private static Regex playerNamePattern = new Regex(@"\{PLAYERNAME\}");


        private static List<string> welcomeTitles = new List<string>
                {
                    "Welcome to deep space, {PLAYERNAME}!",
                    "Prepare for launch, {PLAYERNAME}!",
                    "Cosmic adventures await you, {PLAYERNAME}!",
                    "Journey beyond, {PLAYERNAME}!",
                    "Systems online, {PLAYERNAME} reporting in!",
                    "Explore the galaxy, {PLAYERNAME}!",
                    "Engage thrusters, {PLAYERNAME}!",
                    "Chart new worlds, {PLAYERNAME}!",
                    "Welcome to the stars, {PLAYERNAME}!",
                    "Time to explore, {PLAYERNAME}!",
                    "Prepare for orbit, {PLAYERNAME}!",
                    "Your ship awaits, Captain {PLAYERNAME}!",
                    "Initiating space protocols, {PLAYERNAME}!",
                    "Mission begins now, {PLAYERNAME}!",
                    "Systems ready, {PLAYERNAME}!",
                    "Embark on your journey, {PLAYERNAME}!",
                    "The galaxy is yours, {PLAYERNAME}!",
                    "Adventure starts here, {PLAYERNAME}!",
                    "Ready for liftoff, {PLAYERNAME}?",
                    "Welcome to the void, {PLAYERNAME}!"
                };



        public QuestLog(ulong steamID, SectorAPI targetSector)
        {
            this.steamID = steamID;
            this.sector = targetSector;
            isSectorInfo = true;
        }

        public QuestLog(ulong steamID)
        {
            isSectorInfo = false;
            this.steamID = steamID;



        }

        public void Show(string title = null, string[] details = null)
        {
            if (isVisible)
                return;



            if (!MySession.Static.Players.TryGetIdentity(steamID, out MyIdentity identity))
                return;

            playerIdentity = identity.IdentityId;

            if (isSectorInfo)
            {
                Title = "Welcome " + identity.DisplayName + " to " + sector.SectorName + "!";
                this.details.Clear();
                this.details.Add("Sector " + sector.GetSizeInfo());
                this.details.Add("Players in Sector: " + MySession.Static.Players.GetOnlinePlayerCount());
                if (string.IsNullOrWhiteSpace(sector.SectorDescription))
                    this.details.Add("Description: " + sector.SectorDescription);
            }

            sector = null;
            isVisible = true;
            currentTimer = 0;
            callQuestLog(Title, this.details);
        }

        public bool TryShowMotd()
        {
            if (!MySession.Static.Players.TryGetIdentity(steamID, out MyIdentity identity))
                return false;

            playerIdentity = identity.IdentityId;
            playerDisplayName = identity.DisplayName;

            details.Clear();
            Title = ReplaceStringParameters(Main.Config.MotdTitle);

            if (string.IsNullOrEmpty(Title))
            {
                Title = ReplaceStringParameters(GetRandomTitle().GetRandomItemFromList());
            }

            string motd = ReplaceStringParameters(Main.Config.Motd);
            if (string.IsNullOrEmpty(motd))
                return false;

            details.Add(motd);


            sector = null;
            isVisible = true;
            currentTimer = 0;
            callQuestLog(Title, this.details);
            return true;
        }


        private void callQuestLog(string title, IEnumerable<string> details)
        {
            if (Thread.CurrentThread != MyUtils.MainThread)
            {
                AsyncInvoke.InvokeAsync(() => callQuestLog(title, details));
                return;
            }

            MyVisualScriptLogicProvider.SetQuestlog(true, title, playerIdentity);

            foreach (string detail in details)
                MyVisualScriptLogicProvider.AddQuestlogDetail(detail, false, true, playerIdentity);
        }

        private void closeQuestLog()
        {

            if (Thread.CurrentThread != MyUtils.MainThread)
            {
                AsyncInvoke.InvokeAsync(() => closeQuestLog());
                return;
            }

            MyVisualScriptLogicProvider.SetQuestlog(false, "", playerIdentity);
        }

        public bool update()
        {
            if (currentTimer > joinTime && !isVisible)
            {
                //Reached end of wait time for player join. Just remove it from the dictionary. Likely player failed to connect
                return false;
            }

            if (currentTimer > displayTime)
            {
                closeQuestLog();
                return false;
            }



            currentTimer++;
            return true;
        }


        private static List<string> GetRandomTitle()
        {
            return welcomeTitles;
        }

        public string ReplaceStringParameters(string input)
        {
            return playerNamePattern.Replace(input, playerDisplayName);
        }


    }
}
