using NexusAPI.Structures;
using NGController.Scripts;
using System.Collections.ObjectModel;

namespace NGController.Configs
{
    [System.Reflection.Obfuscation()]
    public class ScriptsConfig : SharedViewModel
    {


        private ObservableCollection<NexusScript> _ConfiguredScripts = new ObservableCollection<NexusScript>();
        public ObservableCollection<NexusScript> ConfiguredScripts { get => _ConfiguredScripts; set => SetValue(ref _ConfiguredScripts, value); }

        
        public override void attachCollectionsChanged()
        {
            
            ConfiguredScripts.CollectionChanged += this.Items_CollectionChanged;
        }
    }
}
