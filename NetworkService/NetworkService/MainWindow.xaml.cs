using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using NetworkService.ViewModel;

namespace NetworkService
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainWindowViewModel();

            // Virtuelna tastatura se prikazuje kad bilo koje tekstualno polje dobije fokus,
            // a krije kada fokus predje na nesto sto nije tekstualno polje.
            EventManager.RegisterClassHandler(typeof(TextBox), GotKeyboardFocusEvent,
                new KeyboardFocusChangedEventHandler(OnTextBoxGotKeyboardFocus));
            EventManager.RegisterClassHandler(typeof(TextBox), LostKeyboardFocusEvent,
                new KeyboardFocusChangedEventHandler(OnTextBoxLostKeyboardFocus));

            // Klik bilo gde van tekstualnog polja (i van same tastature) sakriva tastaturu.
            PreviewMouseDown += OnWindowPreviewMouseDown;
        }

        private void OnWindowPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (Keyboard.Visibility != Visibility.Visible)
            {
                return;
            }

            // Ako je kliknuto u tekstualno polje ili u samu tastaturu - ne diramo je.
            var source = e.OriginalSource as DependencyObject;
            if (IsInsideTextBoxOrKeyboard(source))
            {
                return;
            }

            Keyboard.Visibility = Visibility.Collapsed;
        }

        private bool IsInsideTextBoxOrKeyboard(DependencyObject source)
        {
            while (source != null)
            {
                if (source is TextBox || ReferenceEquals(source, Keyboard))
                {
                    return true;
                }

                // VisualTreeHelper.GetParent radi samo nad Visual elementima.
                if (!(source is Visual) && !(source is System.Windows.Media.Media3D.Visual3D))
                {
                    return false;
                }

                source = VisualTreeHelper.GetParent(source);
            }

            return false;
        }

        private void OnTextBoxGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            Keyboard.AttachTo((TextBox)sender);
            Keyboard.Visibility = Visibility.Visible;
        }

        private void OnTextBoxLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            // Ako fokus prelazi na drugo tekstualno polje, tastatura ostaje (samo se preusmeri).
            if (!(e.NewFocus is TextBox))
            {
                Keyboard.Visibility = Visibility.Collapsed;
            }
        }

        private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
