using System.Windows;
using Wpf.Ui.Controls;

namespace NGController.Views.Windows
{
    /// <summary>
    /// Interaction logic for BulkEditModList.xaml
    /// </summary>
    public partial class BulkEditModList : FluentWindow
    {

        public bool saveAndUpdate = false;

        public string RichTextBoxContent
        {
            get
            {
                return ModListText.Text;
            }set { ModListText.Text = value; }
        }

        public BulkEditModList()
        {
            InitializeComponent();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            saveAndUpdate = true;
            this.Close();
        }
    }
}
