using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace NetworkService.Views
{
    public partial class VirtualKeyboard : UserControl
    {
        private TextBox _target;
        private bool _isUpper = true;
        private readonly List<Button> _letterButtons = new List<Button>();

        private static readonly Brush KeyBackground = Brushes.White;
        private static readonly Brush SpecialKeyBackground = new SolidColorBrush(Color.FromRgb(0xAD, 0xB5, 0xBD));

        public VirtualKeyboard()
        {
            InitializeComponent();
            BuildKeyboard();
        }

        public void AttachTo(TextBox target)
        {
            _target = target;
        }

        #region Izgradnja rasporeda tastera

        private void BuildKeyboard()
        {
            KeyboardRoot.Children.Add(BuildUniformRow("1234567890", isLetter: false));
            KeyboardRoot.Children.Add(BuildUniformRow("QWERTYUIOP", isLetter: true));
            KeyboardRoot.Children.Add(BuildUniformRow("ASDFGHJKL", isLetter: true));
            KeyboardRoot.Children.Add(BuildBottomLetterRow("ZXCVBNM"));
            KeyboardRoot.Children.Add(BuildSpaceRow());
        }

        private UniformGrid BuildUniformRow(string keys, bool isLetter)
        {
            var grid = new UniformGrid { Rows = 1, Columns = keys.Length };
            foreach (char c in keys)
            {
                Button key = CreateKey(c.ToString(), KeyBackground, Character_Click);
                if (isLetter)
                {
                    _letterButtons.Add(key);
                }
                grid.Children.Add(key);
            }
            return grid;
        }

        private Grid BuildBottomLetterRow(string keys)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(keys.Length, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });

            Button shift = CreateKey("⇧", SpecialKeyBackground, Shift_Click);
            shift.ToolTip = "Uppercase/lowercase";
            Grid.SetColumn(shift, 0);
            grid.Children.Add(shift);

            var letters = new UniformGrid { Rows = 1, Columns = keys.Length };
            foreach (char c in keys)
            {
                Button key = CreateKey(c.ToString(), KeyBackground, Character_Click);
                _letterButtons.Add(key);
                letters.Children.Add(key);
            }
            Grid.SetColumn(letters, 1);
            grid.Children.Add(letters);

            Button backspace = CreateKey("⌫", SpecialKeyBackground, Backspace_Click);
            backspace.ToolTip = "Backspace";
            Grid.SetColumn(backspace, 2);
            grid.Children.Add(backspace);

            return grid;
        }

        private Grid BuildSpaceRow()
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });

            Button space = CreateKey("space", KeyBackground, Space_Click);
            Grid.SetColumn(space, 0);
            grid.Children.Add(space);

            Button done = CreateKey("Done", SpecialKeyBackground, Done_Click);
            done.ToolTip = "Close keyboard";
            Grid.SetColumn(done, 1);
            grid.Children.Add(done);

            return grid;
        }

        private Button CreateKey(string label, Brush background, RoutedEventHandler onClick)
        {
            var key = new Button
            {
                Content = label,
                Margin = new Thickness(2),
                Height = 40,
                FontSize = 15,
                Background = background,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)),
                Cursor = Cursors.Hand,
                // Vazno: tasteri ne smeju da preuzmu fokus, da bi ciljni TextBox ostao fokusiran.
                Focusable = false
            };
            key.Click += onClick;
            return key;
        }

        #endregion

        #region Akcije tastera

        private void Character_Click(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            TypeText((string)button.Content);
        }

        private void Space_Click(object sender, RoutedEventArgs e)
        {
            TypeText(" ");
        }

        private void Shift_Click(object sender, RoutedEventArgs e)
        {
            _isUpper = !_isUpper;
            foreach (Button button in _letterButtons)
            {
                string text = (string)button.Content;
                button.Content = _isUpper ? text.ToUpper() : text.ToLower();
            }
        }

        private void Backspace_Click(object sender, RoutedEventArgs e)
        {
            if (_target == null)
            {
                return;
            }

            int start = _target.SelectionStart;
            int length = _target.SelectionLength;
            string text = _target.Text ?? string.Empty;

            if (length > 0)
            {
                _target.Text = text.Remove(start, length);
                _target.SelectionStart = start;
            }
            else if (start > 0)
            {
                _target.Text = text.Remove(start - 1, 1);
                _target.SelectionStart = start - 1;
            }

            _target.SelectionLength = 0;
        }

        private void Done_Click(object sender, RoutedEventArgs e)
        {
            Visibility = Visibility.Collapsed;
        }

        private void TypeText(string text)
        {
            if (_target == null)
            {
                return;
            }

            int start = _target.SelectionStart;
            int length = _target.SelectionLength;
            string current = _target.Text ?? string.Empty;

            if (length > 0)
            {
                current = current.Remove(start, length);
            }

            current = current.Insert(start, text);
            _target.Text = current;
            _target.SelectionStart = start + text.Length;
            _target.SelectionLength = 0;
        }

        #endregion
    }
}
