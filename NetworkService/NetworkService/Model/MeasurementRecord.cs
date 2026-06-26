using System;

namespace NetworkService.Model
{
    public class MeasurementRecord
    {
        public DateTime Time { get; }
        public double Value { get; }
        public bool IsValid { get; }

        public MeasurementRecord(DateTime time, double value)
        {
            Time = time;
            Value = value;
            IsValid = value >= Entity.MinValidValue && value <= Entity.MaxValidValue;
        }
    }
}
