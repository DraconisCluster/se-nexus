using System.Windows.Controls;

namespace NGPlugin.UI
{
    /// <summary>
    /// Interaction logic for UserControlInterface.xaml
    /// </summary>
    public partial class UserControlInterface : UserControl
    {
        public UserControlInterface()
        {
            this.DataContext = Main.Config;
            InitializeComponent();
        }
    }
}
