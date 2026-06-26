using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using NetworkService.Helpers;
using NetworkService.Model;

namespace NetworkService.ViewModel
{
    public class MeasurementGraphViewModel : BindableBase
    {
        public const int MaxPoints = 5;

        private readonly string _logFilePath;

        public ObservableCollection<Entity> Entities { get; }

        private Entity _selectedEntity;

        public Entity SelectedEntity
        {
            get => _selectedEntity;
            set
            {
                // Otkacinje se sa starog entiteta da ne bi nastavili da slusamo njegove izmene.
                if (_selectedEntity != null)
                {
                    _selectedEntity.PropertyChanged -= OnSelectedEntityChanged;
                }

                if (SetProperty(ref _selectedEntity, value))
                {
                    if (_selectedEntity != null)
                    {
                        _selectedEntity.PropertyChanged += OnSelectedEntityChanged;
                    }

                    LoadMeasurements();
                }
            }
        }

        private List<MeasurementRecord> _measurements = new List<MeasurementRecord>();

        public List<MeasurementRecord> Measurements
        {
            get => _measurements;
            private set => SetProperty(ref _measurements, value);
        }

        public MeasurementGraphViewModel(ObservableCollection<Entity> entities, string logFilePath)
        {
            Entities = entities;
            _logFilePath = logFilePath;
        }

        private void OnSelectedEntityChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Entity.Value))
            {
                LoadMeasurements();
            }
        }

        private void LoadMeasurements()
        {
            if (SelectedEntity == null)
            {
                Measurements = new List<MeasurementRecord>();
                return;
            }

            var records = new List<MeasurementRecord>();
            string idMarker = $"(ID {SelectedEntity.Id})";

            foreach (string line in ReadLogLines())
            {
                if (!line.Contains(idMarker))
                {
                    continue;
                }

                if (TryParseLogLine(line, out MeasurementRecord record))
                {
                    records.Add(record);
                }
            }

            // Zadrzavamo samo poslednjih pet (najnovija merenja su na kraju fajla).
            if (records.Count > MaxPoints)
            {
                records = records.GetRange(records.Count - MaxPoints, MaxPoints);
            }

            Measurements = records;
        }

        private IEnumerable<string> ReadLogLines()
        {
            if (!File.Exists(_logFilePath))
            {
                return new string[0];
            }

            try
            {
                var lines = new List<string>();
                using (var stream = new FileStream(_logFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(stream))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        lines.Add(line);
                    }
                }
                return lines;
            }
            catch (IOException)
            {
                // Fajl je trenutno zauzet upisom - preskacemo ovo osvezavanje.
                return new string[0];
            }
        }

        private bool TryParseLogLine(string line, out MeasurementRecord record)
        {
            record = null;

            const string valueMarker = "Vrednost: ";
            const string valueSuffix = " MP";

            int valueStart = line.IndexOf(valueMarker, StringComparison.Ordinal);
            int valueEnd = line.LastIndexOf(valueSuffix, StringComparison.Ordinal);
            if (valueStart < 0 || valueEnd <= valueStart)
            {
                return false;
            }

            valueStart += valueMarker.Length;
            string valueText = line.Substring(valueStart, valueEnd - valueStart).Trim().Replace(',', '.');
            if (!double.TryParse(valueText, NumberStyles.Any, CultureInfo.InvariantCulture, out double value))
            {
                return false;
            }

            // Vremenski trenutak je na pocetku linije (prvih 19 karaktera).
            DateTime time = DateTime.Now;
            if (line.Length >= 19 &&
                DateTime.TryParseExact(line.Substring(0, 19), "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedTime))
            {
                time = parsedTime;
            }

            record = new MeasurementRecord(time, value);
            return true;
        }
    }
}
