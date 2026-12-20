using NGController.Services;
using NexusAPI.Messages;
using System;
using System.Collections.Generic;
using System.Windows.Threading;
using static NexusAPI.Messages.SunRotationMessage;
using System.Threading.Tasks;

namespace NGController.SyncComponents
{
    public class SunRotationSync : ControllerServiceAPI
    {
        private DispatcherTimer Timer;
        private static TimeSpan TickClockSpan = new TimeSpan(0, 0, 0, 1, 0);
        private static int GamesTimeSpawn = 0;
        private readonly ControllerConfigService _configs;

        public SunRotationSync(ControllerConfigService configs)
        {
            _configs = configs;
        }


        public override void StartNetworking()
        {
            //GamesTimeSpawn = 60 * 
            Timer = new DispatcherTimer();
            Timer.Interval = TickClockSpan;
            Timer.Tick += Timer_Tick;
            Timer.Start();
        }

        public override Task StopService()
        {
            Timer?.Stop();
            return base.StopService();
        }
        private void Timer_Tick(object sender, EventArgs e)
        {
            List<SunTime> times = new List<SunTime>();
            foreach(var group in _configs.MainConfigs.ConfiguredSettings)
            {

                if(group.CurrentSunTick >= group.GameSettings.SunRotationIntervalMinutes*60)
                {
                    group.CurrentSunTick = 0;
                }
                else
                {
                    group.CurrentSunTick++;
                }


                times.Add(new SunTime(group.CurrentSunTick, group.GameSettings.SunRotationIntervalMinutes, group.ID));
            }

            SunRotationMessage msg = new SunRotationMessage(times);
            msg.Publish(NexusAPI.Structures.MessageType.SunRotationSync);
        }
    }
}
