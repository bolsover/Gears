using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{

    /// <summary>One line of an imperial reference table: the metric value and its imperial equivalent.</summary>
    public sealed class ImperialRow
    {
        public ImperialRow(string name, string symbol, string formula, double metricValue, string metricUnit, double imperialValue, string imperialUnit)
        {
            Name = name;
            Symbol = symbol;
            Formula = formula;
            MetricValue = metricValue;
            MetricUnit = metricUnit;
            ImperialValue = imperialValue;
            ImperialUnit = imperialUnit;
        }

        public string Name { get; }

        /// <summary>Plain-text symbol, such as "P" or "p".</summary>
        public string Symbol { get; }

        /// <summary>Plain-text conversion formula.</summary>
        public string Formula { get; }

        public double MetricValue { get; }

        public string MetricUnit { get; }

        public double ImperialValue { get; }

        public string ImperialUnit { get; }
    }
}
