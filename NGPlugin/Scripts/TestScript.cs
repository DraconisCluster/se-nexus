using SpaceEngineers.Game.Entities.Blocks;
using Torch.Mod;
using Torch.Mod.Messages;

namespace NGPlugin.Scripts
{

    public class LobbyDirectDX : ScriptAPI
    {
        //IP address of target server
        private int delay = 0;
        private string targetIP = "";
        public string customData_TargetServer = "TargetServerIP";
        private string customData_Delay = "Delay";
        private string buttonPanel_namePattern = "direct";

       
        public override void NexusButtonAction(MyButtonPanel buttonPanel, ulong SteamID, long PlayerID)
        {

            if (buttonPanel.Name.Contains(this.buttonPanel_namePattern))
            {
                string PanelCustomData = buttonPanel.CustomData ?? "";
                string[] lines = PanelCustomData.Split('\n');
                foreach (string line in lines)
                {
                    string[] parts = line.Split('=');
                    if (parts.Length < 2) return;
                    if (parts[0] == customData_TargetServer)
                    {
                        this.targetIP = parts[1];
                    }
                    else if (parts[0] == customData_Delay)
                    {
                        int val = 0;
                        int.TryParse(parts[1], out val);
                        this.delay = val;
                    }
                }
                JoinServerMessage joinMsg = new JoinServerMessage(this.targetIP);
                ModCommunication.SendMessageTo(joinMsg, (ulong)PlayerID);
            }

            base.NexusButtonAction(buttonPanel, SteamID, PlayerID);
        }

    }
}