using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Configuration;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using NetworkService.Helpers;
using NetworkService.Model;

namespace NetworkService.ViewModel
{
    public class MainWindowViewModel : BindableBase, IDialogService, IUndoManager
    {
        private readonly UndoHistory _undoHistory = new UndoHistory();

        public ObservableCollection<Entity> Entities { get; }

        // Po jedan ViewModel za svaki prikaz - cuvaju se da se stanje ne bi gubilo pri navigaciji.
        private readonly NetworkEntitiesViewModel _networkEntitiesViewModel;
        private readonly NetworkDisplayViewModel _networkDisplayViewModel;
        private readonly MeasurementGraphViewModel _measurementGraphViewModel;

        private BindableBase _currentViewModel;

        public BindableBase CurrentViewModel
        {
            get => _currentViewModel;
            set => SetProperty(ref _currentViewModel, value);
        }

        public MyICommand<string> NavCommand { get; }
        public MyICommand HomeCommand { get; }
        public MyICommand UndoCommand { get; }

        private readonly string _entitiesFilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Entities.txt");

        public MainWindowViewModel()
        {
            Entities = new ObservableCollection<Entity>();
            LoadEntities();

            NavCommand = new MyICommand<string>(OnNavigate);
            HomeCommand = new MyICommand(NavigateHome);

            UndoCommand = new MyICommand(_undoHistory.Undo, () => _undoHistory.CanUndo);
            _undoHistory.Changed += () => UndoCommand.RaiseCanExecuteChanged();

            ToastCloseCommand = new MyICommand(HideToast);
            ConfirmYesCommand = new MyICommand(OnConfirmYes);
            ConfirmNoCommand = new MyICommand(HideConfirmation);

            _networkEntitiesViewModel = new NetworkEntitiesViewModel(Entities, this, this);
            _networkDisplayViewModel = new NetworkDisplayViewModel(Entities, this);
            _measurementGraphViewModel = new MeasurementGraphViewModel(Entities, _logFilePath);

            // Direktno postavljanje (bez NavigateTo) - pocetni prikaz se ne belezi u Undo istoriju.
            CurrentViewModel = _networkEntitiesViewModel;

            createListener(); //Povezivanje sa serverskom aplikacijom

            // Pretplata ide posle seed-a, da pocetni entiteti ne bi izazvali restart simulatora.
            Entities.CollectionChanged += OnEntitiesCollectionChanged;

            StartSimulator();
        }

        #region Navigacija

        private void OnNavigate(string destination)
        {
            switch (destination)
            {
                case "Graph":
                    NavigateTo(_measurementGraphViewModel);
                    break;
                case "Network":
                    NavigateTo(_networkDisplayViewModel);
                    break;
                case "Table":
                    NavigateTo(_networkEntitiesViewModel);
                    break;
            }
        }

        private void NavigateHome()
        {
            NavigateTo(_networkEntitiesViewModel);
        }

        private void NavigateTo(BindableBase target)
        {
            if (target == null || target == CurrentViewModel)
            {
                return;
            }

            BindableBase previous = CurrentViewModel;
            CurrentViewModel = target;

            if (previous != null)
            {
                // Undo navigacije samo vraca prethodni prikaz (ne pokrece ponovno belezenje).
                _undoHistory.Record(new RelayUndoableAction(() => CurrentViewModel = previous));
            }
        }

        #endregion

        #region Undo (IUndoManager)

        public void Record(IUndoableAction action)
        {
            _undoHistory.Record(action);
        }

        #endregion

        #region Toast notifikacije

        private string _toastTitle;
        private string _toastMessage;
        private ToastType _toastType;
        private bool _isToastVisible;
        private DispatcherTimer _toastTimer;

        public string ToastTitle
        {
            get => _toastTitle;
            set => SetProperty(ref _toastTitle, value);
        }

        public string ToastMessage
        {
            get => _toastMessage;
            set => SetProperty(ref _toastMessage, value);
        }

        public ToastType ToastType
        {
            get => _toastType;
            set => SetProperty(ref _toastType, value);
        }

        public bool IsToastVisible
        {
            get => _isToastVisible;
            set => SetProperty(ref _isToastVisible, value);
        }

        public MyICommand ToastCloseCommand { get; }

        public void ShowToast(string title, string message, ToastType type)
        {
            ToastTitle = title;
            ToastMessage = message;
            ToastType = type;
            IsToastVisible = true;

            if (_toastTimer == null)
            {
                _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                _toastTimer.Tick += (s, e) => HideToast();
            }

            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void HideToast()
        {
            _toastTimer?.Stop();
            IsToastVisible = false;
        }

        #endregion

        #region Potvrda akcije (Confirmation)

        private string _confirmMessage;
        private bool _isConfirmVisible;
        private Action _confirmCallback;

        public string ConfirmMessage
        {
            get => _confirmMessage;
            set => SetProperty(ref _confirmMessage, value);
        }

        public bool IsConfirmVisible
        {
            get => _isConfirmVisible;
            set => SetProperty(ref _isConfirmVisible, value);
        }

        public MyICommand ConfirmYesCommand { get; }
        public MyICommand ConfirmNoCommand { get; }

        public void RequestConfirmation(string message, Action onConfirmed)
        {
            ConfirmMessage = message;
            _confirmCallback = onConfirmed;
            IsConfirmVisible = true;
        }

        private void OnConfirmYes()
        {
            // Callback se mora sacuvati pre HideConfirmation(), jer ona brise _confirmCallback.
            Action callback = _confirmCallback;
            HideConfirmation();
            callback?.Invoke();
        }

        private void HideConfirmation()
        {
            IsConfirmVisible = false;
            _confirmCallback = null;
        }

        #endregion

        #region Komunikacija sa simulatorom

        private void createListener()
        {
            var tcp = new TcpListener(IPAddress.Any, 25675);
            tcp.Start();

            var listeningThread = new Thread(() =>
            {
                while (true)
                {
                    var tcpClient = tcp.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(param =>
                    {
                        //Prijem poruke
                        NetworkStream stream = tcpClient.GetStream();
                        string incomming;
                        byte[] bytes = new byte[1024];
                        int i = stream.Read(bytes, 0, bytes.Length);
                        //Primljena poruka je sacuvana u incomming stringu
                        incomming = System.Text.Encoding.ASCII.GetString(bytes, 0, i);

                        //Ukoliko je primljena poruka pitanje koliko objekata ima u sistemu -> odgovor
                        if (incomming.Equals("Need object count"))
                        {
                            //Salje se ukupan broj entiteta pod monitoringom (duzina liste).
                            Byte[] data = System.Text.Encoding.ASCII.GetBytes(Entities.Count.ToString());
                            stream.Write(data, 0, data.Length);
                        }
                        else
                        {
                            //U suprotnom, server je poslao promenu stanja nekog objekta u sistemu
                            Console.WriteLine(incomming); //Na primer: "Entitet_1:272"
                            ProcessMeasurement(incomming);
                        }
                    }, null);
                }
            });

            listeningThread.IsBackground = true;
            listeningThread.Start();
        }

        // Putanja do Log datoteke (u izlaznom direktorijumu aplikacije) i brava za bezbedan upis.
        private readonly string _logFilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log.txt");
        private readonly object _logLock = new object();

        private void ProcessMeasurement(string message)
        {
            string[] parts = message.Split(':');
            if (parts.Length != 2)
            {
                return;
            }

            // Indeks entiteta (N) odgovara poziciji u listi (broji se od nule).
            int underscoreIndex = parts[0].LastIndexOf('_');
            if (underscoreIndex < 0 ||
                !int.TryParse(parts[0].Substring(underscoreIndex + 1), out int entityIndex))
            {
                return;
            }

            // Vrednost - prihvatamo i zarez i tacku kao decimalni separator.
            string valueText = parts[1].Trim().Replace(',', '.');
            if (!double.TryParse(valueText, NumberStyles.Any, CultureInfo.InvariantCulture, out double value))
            {
                return;
            }

            DateTime timestamp = DateTime.Now;

            // Azuriranje liste/entiteta mora ici preko UI thread-a (poruka stize sa drugog thread-a).
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (entityIndex < 0 || entityIndex >= Entities.Count)
                {
                    // Indeks van opsega (npr. simulator jos nije restartovan nakon izmene liste).
                    WriteToLog(timestamp, null, entityIndex, value);
                    return;
                }

                Entity entity = Entities[entityIndex];
                entity.Value = value; // Pokrece i azuriranje IsValid (boja u tabeli) preko bindinga.

                WriteToLog(timestamp, entity, entityIndex, value);
            });
        }

        private void WriteToLog(DateTime timestamp, Entity entity, int entityIndex, double value)
        {
            string reference = entity != null
                ? $"Entitet \"{entity.Name}\" (ID {entity.Id})"
                : $"Entitet indeks {entityIndex}";

            string line = string.Format(
                CultureInfo.InvariantCulture,
                "{0:yyyy-MM-dd HH:mm:ss} : {1}, Vrednost: {2} MP",
                timestamp, reference, value);

            lock (_logLock)
            {
                File.AppendAllText(_logFilePath, line + Environment.NewLine);
            }
        }

        #endregion

        #region Upravljanje MeteringSimulator procesom

        private Process _simulatorProcess;

        private string ResolveSimulatorPath()
        {
            string configured = ConfigurationManager.AppSettings["MeteringSimulatorPath"];
            if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
            {
                return configured;
            }

            // Fallback: ...\MeteringSimulator\MeteringSimulator\bin\Debug\MeteringSimulator.exe
            // (5 nivoa iznad NetworkService bin\Debug foldera, pa u susedni projekat).
            return Path.GetFullPath(Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "..", "..", "..", "..",
                "MeteringSimulator", "MeteringSimulator", "bin", "Debug", "MeteringSimulator.exe"));
        }

        private void StartSimulator()
        {
            try
            {
                string path = ResolveSimulatorPath();
                if (!File.Exists(path))
                {
                    Console.WriteLine($"MeteringSimulator nije pronadjen na putanji: {path}");
                    return;
                }

                _simulatorProcess = Process.Start(new ProcessStartInfo(path)
                {
                    WorkingDirectory = Path.GetDirectoryName(path)
                });
            }
            catch (Exception e)
            {
                Console.WriteLine($"Greska pri pokretanju simulatora: {e.Message}");
            }
        }

        private void RestartSimulator()
        {
            try
            {
                if (_simulatorProcess != null && !_simulatorProcess.HasExited)
                {
                    _simulatorProcess.Kill();
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Greska pri gasenju simulatora: {e.Message}");
            }
            finally
            {
                _simulatorProcess = null;
            }

            StartSimulator();
        }

        private void OnEntitiesCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add ||
                e.Action == NotifyCollectionChangedAction.Remove ||
                e.Action == NotifyCollectionChangedAction.Reset)
            {
                RestartSimulator();
                SaveEntities();
            }
        }

        #endregion

        #region Perzistencija liste entiteta

        private void LoadEntities()
        {
            List<Entity> loaded = EntityRepository.Load(_entitiesFilePath);

            if (loaded.Count == 0)
            {
                Entities.Add(new Entity { Id = 1, Name = "Valve A1", Type = EntityTypeProvider.Types[0], Value = 8.4 });
                Entities.Add(new Entity { Id = 2, Name = "Valve B2", Type = EntityTypeProvider.Types[1], Value = 12.1 });
                Entities.Add(new Entity { Id = 3, Name = "Valve C3", Type = EntityTypeProvider.Types[0], Value = 6.7 });
                SaveEntities();
            }
            else
            {
                foreach (Entity entity in loaded)
                {
                    Entities.Add(entity);
                }
            }
        }

        private void SaveEntities()
        {
            try
            {
                EntityRepository.Save(_entitiesFilePath, Entities);
            }
            catch (IOException e)
            {
                Console.WriteLine($"Greska pri cuvanju entiteta: {e.Message}");
            }
        }

        #endregion
    }
}
