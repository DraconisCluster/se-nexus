using System;
using System.Collections.Generic;
using System.Windows.Threading;
using Wpf.Ui.Controls;

namespace NGController.Views.Windows
{
    /// <summary>
    /// Interaction logic for LoadingWindow.xaml
    /// </summary>
    public partial class LoadingWindow : FluentWindow
    {

        private DispatcherTimer textTime;
        private List<string> DynamicText;

        public LoadingWindow(string Title, List<string> DynamicText) 
        {
            this.Title = Title;
            InitializeComponent();

            textTime = new DispatcherTimer();
            this.DynamicText = DynamicText;
            textTime.Tick += TextTime_Tick;
            textTime.Interval = TimeSpan.FromSeconds(2);
     

            ShowText(GetRandomStringFromList(DynamicText));
            textTime.Start();
        }



        private void TextTime_Tick(object sender, EventArgs e)
        {
            ShowText(GetRandomStringFromList(DynamicText));
            textTime.Start();
        }

        public void ShowText(string text)
        {
            LoadingText.Text = text;
        }


        static string GetRandomStringFromList(List<string> list)
        {
            if (list == null || list.Count == 0)
            {
                throw new ArgumentException("The list cannot be null or empty.");
            }

            Random random = new Random();
            int randomIndex = random.Next(list.Count); // Get a random index
            return list[randomIndex]; // Return the item at the random index
        }
    }
}
