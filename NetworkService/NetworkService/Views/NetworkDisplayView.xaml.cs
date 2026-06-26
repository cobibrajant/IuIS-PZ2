using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using NetworkService.Model;
using NetworkService.ViewModel;

namespace NetworkService.Views
{
    public partial class NetworkDisplayView : UserControl
    {
        private NetworkDisplayViewModel _viewModel;

        // Svako polje mreze je jedna Canvas kontrola (drop meta), uokvirena Border-om (izgled).
        private readonly Canvas[] _cells = new Canvas[NetworkDisplayViewModel.SlotCount];
        private readonly Border[] _frames = new Border[NetworkDisplayViewModel.SlotCount];
        private readonly ContentControl[] _cellContents = new ContentControl[NetworkDisplayViewModel.SlotCount];

        private Point _dragStart;
        private bool _dragInProgress;

        private Entity _connectionSource;
        private Border _connectionSourceFrame;

        // Providna pozadina polja - da bi linije veza prolazile kroz mrezu i bile vidljive.
        // (Transparent je i dalje "hit-testable", pa Drag&Drop radi normalno.)
        private static readonly Brush CellBackground = Brushes.Transparent;
        private static readonly Brush CellBorder = new SolidColorBrush(Color.FromRgb(0xC8, 0xC8, 0xC8));
        private static readonly Brush SelectedBorder = new SolidColorBrush(Color.FromRgb(0xFF, 0x99, 0x00));
        private static readonly Brush LineBrush = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33));

        public NetworkDisplayView()
        {
            InitializeComponent();

            BuildCells();

            DataContextChanged += OnDataContextChanged;
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;

            // Linije se ponovo iscrtavaju kada se promeni velicina mreze.
            CellsGrid.SizeChanged += (s, e) => RedrawLines();

            // TreeView je i izvor prevlacenja i meta za vracanje entiteta sa mreze.
            EntitiesTree.PreviewMouseLeftButtonDown += Tree_PreviewMouseLeftButtonDown;
            EntitiesTree.PreviewMouseMove += Tree_PreviewMouseMove;
            EntitiesTree.AllowDrop = true;
            EntitiesTree.Drop += Tree_Drop;
        }

        private void BuildCells()
        {
            var nodeTemplate = (DataTemplate)FindResource("NodeTemplate");

            for (int i = 0; i < _cells.Length; i++)
            {
                var content = new ContentControl
                {
                    ContentTemplate = nodeTemplate,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    VerticalContentAlignment = VerticalAlignment.Stretch
                };

                var canvas = new Canvas
                {
                    Background = CellBackground,
                    AllowDrop = true,
                    Tag = i
                };
                canvas.Children.Add(content);

                // Sadrzaj (cvor) se rasteze preko cele Canvas povrsine.
                canvas.SizeChanged += (s, e) =>
                {
                    content.Width = canvas.ActualWidth;
                    content.Height = canvas.ActualHeight;
                };

                canvas.PreviewMouseLeftButtonDown += Cell_PreviewMouseLeftButtonDown;
                canvas.PreviewMouseMove += Cell_PreviewMouseMove;
                canvas.MouseLeftButtonUp += Cell_MouseLeftButtonUp;
                canvas.Drop += Cell_Drop;

                var frame = new Border
                {
                    Margin = new Thickness(3),
                    BorderBrush = CellBorder,
                    BorderThickness = new Thickness(1),
                    Child = canvas
                };

                _cells[i] = canvas;
                _frames[i] = frame;
                _cellContents[i] = content;
                CellsGrid.Children.Add(frame);
            }
        }

        #region Pretplata na ViewModel

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.StateChanged -= OnStateChanged;
            }

            _viewModel = e.NewValue as NetworkDisplayViewModel;

            if (_viewModel != null)
            {
                _viewModel.StateChanged += OnStateChanged;
            }

            Rebuild();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.StateChanged -= OnStateChanged;
                _viewModel.StateChanged += OnStateChanged;
            }

            Rebuild();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.StateChanged -= OnStateChanged;
            }
        }

        private void OnStateChanged()
        {
            Rebuild();
        }

        #endregion

        private void Rebuild()
        {
            ClearConnectionSelection();

            if (_viewModel == null)
            {
                return;
            }

            for (int i = 0; i < _cells.Length; i++)
            {
                Entity entity = _viewModel.Slots[i];
                _cellContents[i].Content = entity;
                // Tacka (NodeTemplate) se prikazuje samo kad polje ima entitet -
                // praznim poljima dijagonalna linija prolazi "kroz" njih bez vizuelne tacke.
                _cellContents[i].Visibility = entity != null ? Visibility.Visible : Visibility.Collapsed;
            }

            // Linije iscrtavamo nakon sto se zavrsi raspored (da polja imaju velicinu).
            Dispatcher.BeginInvoke(new Action(RedrawLines), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        #region Drag&Drop - polja na mrezi

        private void Cell_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStart = e.GetPosition(null);
            _dragInProgress = false;
        }

        private void Cell_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || _dragInProgress)
            {
                return;
            }

            Vector diff = _dragStart - e.GetPosition(null);
            if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
            {
                return;
            }

            var canvas = (Canvas)sender;
            int index = (int)canvas.Tag;
            Entity entity = _viewModel?.Slots[index];
            if (entity == null)
            {
                return;
            }

            _dragInProgress = true;
            var data = new DataObject(typeof(Entity), entity);
            DragDrop.DoDragDrop(canvas, data, DragDropEffects.Move);
        }

        private void Cell_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(Entity)))
            {
                return;
            }

            var entity = (Entity)e.Data.GetData(typeof(Entity));
            var canvas = (Canvas)sender;
            int targetIndex = (int)canvas.Tag;

            // Prevlacenje je dozvoljeno samo na slobodno polje (ili na isto polje - bez efekta).
            Entity occupant = _viewModel.Slots[targetIndex];
            if (occupant != null && occupant != entity)
            {
                return;
            }

            _viewModel.PlaceOrMove(entity, targetIndex);
        }

        #endregion

        #region Povezivanje cvorova (klik na dva entiteta)

        private void Cell_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // Ako se upravo desilo prevlacenje, ovo nije klik za povezivanje.
            if (_dragInProgress)
            {
                return;
            }

            var canvas = (Canvas)sender;
            int index = (int)canvas.Tag;
            Entity entity = _viewModel?.Slots[index];

            if (entity == null)
            {
                ClearConnectionSelection();
                return;
            }

            if (_connectionSource == null)
            {
                _connectionSource = entity;
                _connectionSourceFrame = _frames[index];
                _connectionSourceFrame.BorderBrush = SelectedBorder;
                _connectionSourceFrame.BorderThickness = new Thickness(2);
            }
            else if (_connectionSource == entity)
            {
                ClearConnectionSelection();
            }
            else
            {
                // Drugi cvor - ako su vec povezani, ovaj klik UKLANJA tu vezu (toggle),
                // u suprotnom se pravi nova veza (duple veze i veza sa samim sobom su sprecene u VM-u).
                if (_viewModel.AreConnected(_connectionSource, entity))
                {
                    _viewModel.RemoveConnection(_connectionSource, entity);
                }
                else
                {
                    _viewModel.AddConnection(_connectionSource, entity);
                }

                ClearConnectionSelection();
            }
        }

        private void ClearConnectionSelection()
        {
            if (_connectionSourceFrame != null)
            {
                _connectionSourceFrame.BorderBrush = CellBorder;
                _connectionSourceFrame.BorderThickness = new Thickness(1);
            }

            _connectionSource = null;
            _connectionSourceFrame = null;
        }

        #endregion

        #region Drag&Drop - TreeView (izvor i meta za vracanje)

        private void Tree_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStart = e.GetPosition(null);
            _dragInProgress = false;
        }

        private void Tree_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || _dragInProgress)
            {
                return;
            }

            Vector diff = _dragStart - e.GetPosition(null);
            if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
            {
                return;
            }

            Entity entity = GetEntityFromTree(e.OriginalSource as DependencyObject);
            if (entity == null)
            {
                return;
            }

            _dragInProgress = true;
            var data = new DataObject(typeof(Entity), entity);
            DragDrop.DoDragDrop(EntitiesTree, data, DragDropEffects.Move);
        }

        private void Tree_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(Entity)))
            {
                return;
            }

            var entity = (Entity)e.Data.GetData(typeof(Entity));
            _viewModel.ReturnToTree(entity);
        }

        private Entity GetEntityFromTree(DependencyObject source)
        {
            while (source != null && !(source is TreeViewItem))
            {
                source = VisualTreeHelper.GetParent(source);
            }

            return (source as TreeViewItem)?.DataContext as Entity;
        }

        #endregion

        #region Crtanje linija

        private void RedrawLines()
        {
            LinesCanvas.Children.Clear();

            if (_viewModel == null)
            {
                return;
            }

            foreach (Connection connection in _viewModel.Connections)
            {
                int aIndex = _viewModel.IndexOf(connection.First);
                int bIndex = _viewModel.IndexOf(connection.Second);
                if (aIndex < 0 || bIndex < 0)
                {
                    continue; // jedan od entiteta nije (vise) na mrezi
                }

                Point a = CellCenter(_cells[aIndex]);
                Point b = CellCenter(_cells[bIndex]);

                LinesCanvas.Children.Add(new Line
                {
                    X1 = a.X,
                    Y1 = a.Y,
                    X2 = b.X,
                    Y2 = b.Y,
                    Stroke = LineBrush,
                    StrokeThickness = 2
                });
            }
        }

        private Point CellCenter(Canvas cell)
        {
            var center = new Point(cell.ActualWidth / 2, cell.ActualHeight / 2);
            return cell.TranslatePoint(center, LinesCanvas);
        }

        #endregion
    }
}
