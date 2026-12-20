using NLog;
using System.Windows.Documents;
using System.Windows.Threading;
using NexusAPI.Messages;
using System.Windows.Media;
using System;
using System.Windows;
using Wpf.Ui.Controls;
using RichTextBox = System.Windows.Controls.RichTextBox;
using NGController.Logging;
using NGController.SyncComponents;
using System.ComponentModel;
using System.Windows.Data;

namespace NGController.Views.Pages
{
    /// <summary>
    /// Interaction logic for DashboardPage.xaml
    /// </summary>
    public partial class DashboardPage : INavigableView<ViewModels.DashboardViewModel>
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private readonly ChatSync _chatSync;

        private readonly string[] _paletteResources = new string[20]
{
        "PalettePrimaryBrush", "PaletteRedBrush", "PalettePinkBrush", "PalettePurpleBrush", "PaletteDeepPurpleBrush", "PaletteIndigoBrush", "PaletteBlueBrush", "PaletteLightBlueBrush", "PaletteCyanBrush", "PaletteTealBrush",
        "PaletteGreenBrush", "PaletteLightGreenBrush", "PaletteLimeBrush", "PaletteYellowBrush", "PaletteAmberBrush", "PaletteOrangeBrush", "PaletteDeepOrangeBrush", "PaletteBrownBrush", "PaletteGreyBrush", "PaletteBlueGreyBrush"
};


        public ViewModels.DashboardViewModel ViewModel
        {
            get;
        }

        public DashboardPage(ViewModels.DashboardViewModel viewModel, ChatSync chatSync)
        {
            ViewModel = viewModel;
            _chatSync = chatSync;
            DataContext = this;


            this.Loaded += DashboardPage_Loaded;



            InitializeComponent();
            AttachConsole();

            // Create a sorted view of OnlineServers and bind it to the ItemsControl
            try
            {
                if (ViewModel?.OnlineServers != null)
                {
                    var cvs = new CollectionViewSource { Source = ViewModel.OnlineServers };
                    cvs.SortDescriptions.Add(new SortDescription("ServerId", ListSortDirection.Ascending));
                    OnlineServersControl.ItemsSource = cvs.View;
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
            
        }

        private void DashboardPage_Loaded(object sender, System.Windows.RoutedEventArgs e)
        {
            _chatSync.MessageReceived += ShowChatMessage;

            ChatSyncMessage msg = new ChatSyncMessage();
            msg.AuthorDisplayName = "CONTROLLER";
            msg.Text = "Game Chat Ready";
            msg.Channel = 4;
            ShowChatMessage(msg);
            this.Loaded -= DashboardPage_Loaded;
        }

        private void AttachConsole()
        {
            FlowDocumentTarget target = LogManager.Configuration.FindTargetByName(FlowDocumentTarget.NLogName) as FlowDocumentTarget;
            if (target == null)
                return;

            target.Attach(ConsoleText.Document);

            ConsoleText.FontSize = 12;
            ConsoleText.TextChanged += ConsoleText_TextChanged;
        }

        private void ConsoleText_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            var textBox = (RichTextBox)sender;


            bool isScrolledToEnd = IsRichTextBoxScrolledToEnd(textBox);
            if (isScrolledToEnd)
            {
                ConsoleText.ScrollToEnd();
                // The RichTextBox is scrolled to the end
            }
            else
            {
                // The RichTextBox is not scrolled to the end
            }
        }

        private bool IsRichTextBoxScrolledToEnd(RichTextBox richTextBox)
        {


            double verticalOffset = richTextBox.VerticalOffset;
            double scrollableHeight = richTextBox.ExtentHeight - richTextBox.ViewportHeight;

            // Compare the vertical offset with the maximum scrollable height
            return verticalOffset >= scrollableHeight;
        }


        // Called from network threads; the chat box is only touched on the UI thread.
        private void ShowChatMessage(ChatSyncMessage msg)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action<ChatSyncMessage>(ShowChatMessage), msg);
                return;
            }


            try
            {
                Paragraph paragraph = new Paragraph();
                paragraph.TextIndent = 0;
                paragraph.FontSize = 12;
                paragraph.LineHeight = 7;
                paragraph.FontFamily = new FontFamily("Arial");
                string currentTime = DateTime.Now.ToString("hh:mm:ss");


                Run author = null;
                Run text = null;


                switch (msg.Channel)
                {
                    case 0: //Global

                        author = new Run($"[{currentTime}] {msg.AuthorDisplayName}: ");
                        author.Foreground = (Brush)Application.Current.Resources["PaletteOrangeBrush"];


                        text = new Run($"{msg.Text}");

                        break;

                    case 1: //GlobalScripted

                        break;


                    case 2: //Faction
                        author = new Run($"[{currentTime}] ({msg.FactionDisplayName}) {msg.AuthorDisplayName}: ");
                        author.Foreground = (Brush)Application.Current.Resources["PaletteGreenBrush"];


                        text = new Run($"{msg.Text}");
                        text.Foreground = (Brush)Application.Current.Resources["PaletteGreenBrush"];
                        break;

                    case 3: //Private

                        break;

                    case 4: //ChatBot
                        author = new Run($"[{currentTime}] {msg.AuthorDisplayName}: ");
                        author.Foreground = (Brush)Application.Current.Resources["PaletteAmberBrush"];


                        text = new Run($"{msg.Text}");
                        text.Foreground = (Brush)Application.Current.Resources["PaletteAmberBrush"];
                        break;

                    default:
                        break;
                }


                if (author == null || text == null)
                    return;


                paragraph.Inlines.Add(author);
                paragraph.Inlines.Add(text);

                IngameText.Document.Blocks.Add(paragraph);


                if (IngameText.Document.Blocks.Count > 800)
                {
                    // Remove oldest messages
                    while (IngameText.Document.Blocks.Count > 500)
                        IngameText.Document.Blocks.Remove(IngameText.Document.Blocks.FirstBlock);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }




        }

        private void ListView_PreviewMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            //Prevent from clicking
            e.Handled = true;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            SendChat();
        }

        // Enter sends; Shift+Enter adds a new line.
        private void ChatBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Shift) == 0)
            {
                e.Handled = true;
                SendChat();
            }
        }

        // Sends the chat box text to global chat on every server.
        private void SendChat()
        {
            string text = ChatBox.Text?.Trim();
            ChatBox.Clear();
            if (string.IsNullOrEmpty(text))
                return;

            try
            {
                _chatSync.SendGlobal(text);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to send chat message");
            }
        }
    }
}