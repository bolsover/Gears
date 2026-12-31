using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Calculator.Assemblies;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Analysis
{
    /// <summary>Calculates shaft power and torque through gear meshes, timing belts and roller chains.</summary>
    public static class PowerFlowAnalyzer
    {
        private const double NewtonMetresPerKwRpm = 9549.29658551372;

        public static PowerFlowReport Analyze(GearAssembly assembly, DesignCase designCase, Shaft inputShaft = null)
        {
            if (assembly == null) throw new ArgumentNullException(nameof(assembly));
            if (designCase == null) throw new ArgumentNullException(nameof(designCase));
            if (assembly.Shafts.Count == 0) throw new InvalidOperationException("The assembly has no shafts.");
            if (!IsFinite(designCase.InputPowerKw) || designCase.InputPowerKw < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(designCase), "Input power must be a finite, non-negative value in kW.");
            }

            if (!IsFinite(designCase.InputSpeedRpm))
            {
                throw new ArgumentOutOfRangeException(nameof(designCase), "Input speed must be a finite value in rpm.");
            }

            if (designCase.InputPowerKw > 0.0 && Math.Abs(designCase.InputSpeedRpm) < 1e-12)
            {
                throw new InvalidOperationException("A positive input power cannot be applied at zero input speed.");
            }

            inputShaft = inputShaft ?? assembly.Shafts[0];
            var speedReport = GearTrainAnalyzer.Analyze(assembly, inputShaft, designCase.InputSpeedRpm);
            var connections = GetConnections(assembly);
            var outgoing = assembly.Shafts.ToDictionary(shaft => shaft, _ => new List<PowerConnection>());
            var incomingCount = assembly.Shafts.ToDictionary(shaft => shaft, _ => 0);
            var adjacent = assembly.Shafts.ToDictionary(shaft => shaft, _ => new List<Shaft>());
            foreach (var connection in connections)
            {
                outgoing[connection.DriverShaft].Add(connection);
                incomingCount[connection.DrivenShaft]++;
                adjacent[connection.DriverShaft].Add(connection.DrivenShaft);
                adjacent[connection.DrivenShaft].Add(connection.DriverShaft);
            }

            var reachable = Traverse(inputShaft, outgoing);
            var cycleNodes = FindCycleNodes(assembly.Shafts, outgoing);
            var ambiguousSeeds = new HashSet<Shaft>(cycleNodes);
            foreach (var shaft in reachable)
            {
                if (incomingCount[shaft] > 1) ambiguousSeeds.Add(shaft);
            }

            var ambiguous = TraverseUndirected(ambiguousSeeds, adjacent);
            var warnings = new List<string>();
            if (cycleNodes.Count > 0)
            {
                warnings.Add("A closed power loop is present; power and torque in the connected loop are undetermined.");
            }

            if (reachable.Any(shaft => incomingCount[shaft] > 1))
            {
                warnings.Add("Multiple drive paths converge on a shaft; power sharing between those paths is undetermined.");
            }

            var outputs = reachable.Where(shaft => !ReferenceEquals(shaft, inputShaft) && outgoing[shaft].Count == 0).ToList();
            var shares = NormalizeShares(outputs);
            var hasOutputShares = shares.Count > 0;
            if (reachable.Count > 1 && outputs.Count == 0 && ambiguous.Count == 0)
            {
                warnings.Add("No output shaft is reachable from the input shaft.");
            }
            else if (outputs.Count > 0 && !hasOutputShares)
            {
                warnings.Add("All connected output shafts have a zero output share; their power flow is undetermined.");
            }

            Dictionary<Shaft, double> requiredPower = null;
            var inputRequirement = 0.0;
            if (ambiguous.Count == 0 && hasOutputShares)
            {
                requiredPower = new Dictionary<Shaft, double>();
                inputRequirement = RequiredPower(inputShaft, outgoing, shares, requiredPower);
            }

            var scale = requiredPower != null && inputRequirement > 0.0
                ? designCase.InputPowerKw / inputRequirement
                : 0.0;
            if (!IsFinite(scale)) throw new InvalidOperationException("The power-flow calculation exceeded the supported numeric range.");

            var speedByShaft = speedReport.Shafts.ToDictionary(row => row.ShaftId, row => row);
            var shaftRows = new List<ShaftPowerRow>();
            var totalOutputPower = 0.0;
            foreach (var shaft in assembly.Shafts)
            {
                var speedRow = speedByShaft[shaft.Id];
                if (ReferenceEquals(shaft, inputShaft))
                {
                    var inputLoad = BuildShaftRow(shaft, speedRow, designCase.InputPowerKw, PowerFlowStatus.Determined, null);
                    shaftRows.Add(inputLoad.Row);
                    if (inputLoad.Reason != null) warnings.Add(inputLoad.Reason);
                    continue;
                }

                if (ambiguous.Contains(shaft))
                {
                    shaftRows.Add(new ShaftPowerRow(shaft.Id, speedRow.IsLinear, speedRow.SpeedRpm, null, null, null,
                        PowerFlowStatus.Undetermined, "Power sharing in this connected drive loop is not determined."));
                    continue;
                }

                if (!reachable.Contains(shaft))
                {
                    shaftRows.Add(new ShaftPowerRow(shaft.Id, speedRow.IsLinear, speedRow.SpeedRpm, null, null, null,
                        PowerFlowStatus.Disconnected, "Not connected to the input shaft."));
                    continue;
                }

                if (!hasOutputShares || requiredPower == null)
                {
                    shaftRows.Add(new ShaftPowerRow(shaft.Id, speedRow.IsLinear, speedRow.SpeedRpm, null, null, null,
                        PowerFlowStatus.Undetermined, "No positive output share is assigned."));
                    continue;
                }

                var power = requiredPower[shaft] * scale;
                var load = BuildShaftRow(shaft, speedRow, power, PowerFlowStatus.Determined, null);
                shaftRows.Add(load.Row);
                if (load.Reason != null) warnings.Add(load.Reason);
                if (outgoing[shaft].Count == 0) totalOutputPower += power;
            }

            var connectionRows = new List<PowerFlowConnectionRow>();
            foreach (var connection in connections)
            {
                if (ambiguous.Contains(connection.DriverShaft) || ambiguous.Contains(connection.DrivenShaft))
                {
                    connectionRows.Add(new PowerFlowConnectionRow(connection.DriverShaft.Id, connection.DrivenShaft.Id,
                        connection.Efficiency, null, null, PowerFlowStatus.Undetermined));
                }
                else if (!reachable.Contains(connection.DriverShaft) || !reachable.Contains(connection.DrivenShaft))
                {
                    connectionRows.Add(new PowerFlowConnectionRow(connection.DriverShaft.Id, connection.DrivenShaft.Id,
                        connection.Efficiency, null, null, PowerFlowStatus.Disconnected));
                }
                else if (requiredPower == null)
                {
                    connectionRows.Add(new PowerFlowConnectionRow(connection.DriverShaft.Id, connection.DrivenShaft.Id,
                        connection.Efficiency, null, null, PowerFlowStatus.Undetermined));
                }
                else
                {
                    var outputPower = requiredPower[connection.DrivenShaft] * scale;
                    connectionRows.Add(new PowerFlowConnectionRow(connection.DriverShaft.Id, connection.DrivenShaft.Id,
                        connection.Efficiency, outputPower / connection.Efficiency, outputPower, PowerFlowStatus.Determined));
                }
            }

            return new PowerFlowReport(inputShaft.Id, designCase.InputPowerKw, designCase.InputSpeedRpm, totalOutputPower,
                shaftRows, connectionRows, warnings);
        }

        private static List<PowerConnection> GetConnections(GearAssembly assembly)
        {
            var connections = new List<PowerConnection>();
            foreach (var relation in assembly.Relations)
            {
                if (assembly.FindMount(relation.Driver, out var driverShaft) == null || assembly.FindMount(relation.Driven, out var drivenShaft) == null)
                {
                    throw new InvalidOperationException("A gear-mesh connection refers to a gear that is not mounted on an assembly shaft.");
                }

                connections.Add(new PowerConnection(driverShaft, drivenShaft, GearTrainAnalyzer.SpeedFactor(relation), relation.Efficiency));
            }

            foreach (var belt in assembly.Belts)
            {
                if (assembly.FindMount(belt.Driver, out var driverShaft) == null || assembly.FindMount(belt.Driven, out var drivenShaft) == null)
                {
                    throw new InvalidOperationException($"Belt '{belt.Id}' refers to a pulley that is not mounted on an assembly shaft.");
                }

                connections.Add(new PowerConnection(driverShaft, drivenShaft, 1.0 / belt.GearRatio, belt.Efficiency));
            }

            foreach (var chain in assembly.Chains)
            {
                if (assembly.FindMount(chain.Driver, out var driverShaft) == null || assembly.FindMount(chain.Driven, out var drivenShaft) == null)
                {
                    throw new InvalidOperationException($"Chain '{chain.Id}' refers to a sprocket that is not mounted on an assembly shaft.");
                }

                connections.Add(new PowerConnection(driverShaft, drivenShaft, 1.0 / chain.GearRatio, chain.Efficiency));
            }

            return connections;
        }

        private static HashSet<Shaft> Traverse(Shaft start, IReadOnlyDictionary<Shaft, List<PowerConnection>> outgoing)
        {
            var visited = new HashSet<Shaft> { start };
            var queue = new Queue<Shaft>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var connection in outgoing[current])
                {
                    if (visited.Add(connection.DrivenShaft)) queue.Enqueue(connection.DrivenShaft);
                }
            }

            return visited;
        }

        private static HashSet<Shaft> TraverseUndirected(IEnumerable<Shaft> starts, IReadOnlyDictionary<Shaft, List<Shaft>> adjacent)
        {
            var visited = new HashSet<Shaft>();
            var queue = new Queue<Shaft>(starts);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (!visited.Add(current)) continue;
                foreach (var next in adjacent[current]) queue.Enqueue(next);
            }

            return visited;
        }

        private static HashSet<Shaft> FindCycleNodes(IReadOnlyCollection<Shaft> shafts, IReadOnlyDictionary<Shaft, List<PowerConnection>> outgoing)
        {
            var state = new Dictionary<Shaft, int>();
            var path = new List<Shaft>();
            var cycleNodes = new HashSet<Shaft>();
            Action<Shaft> visit = null;
            visit = current =>
            {
                state[current] = 1;
                path.Add(current);
                foreach (var connection in outgoing[current])
                {
                    var next = connection.DrivenShaft;
                    if (!state.TryGetValue(next, out var nextState))
                    {
                        visit(next);
                    }
                    else if (nextState == 1)
                    {
                        var start = path.FindLastIndex(shaft => ReferenceEquals(shaft, next));
                        for (var i = start; i < path.Count; i++) cycleNodes.Add(path[i]);
                    }
                }

                path.RemoveAt(path.Count - 1);
                state[current] = 2;
            };

            foreach (var shaft in shafts)
            {
                if (!state.ContainsKey(shaft)) visit(shaft);
            }

            return cycleNodes;
        }

        private static Dictionary<Shaft, double> NormalizeShares(IReadOnlyCollection<Shaft> outputs)
        {
            var shares = new Dictionary<Shaft, double>();
            if (outputs.Count == 0) return shares;

            var maximum = outputs.Max(shaft => shaft.OutputShare);
            if (maximum <= 0.0) return shares;
            var scaledTotal = outputs.Sum(shaft => shaft.OutputShare / maximum);
            foreach (var shaft in outputs) shares[shaft] = (shaft.OutputShare / maximum) / scaledTotal;
            return shares;
        }

        private static double RequiredPower(Shaft shaft, IReadOnlyDictionary<Shaft, List<PowerConnection>> outgoing,
            IReadOnlyDictionary<Shaft, double> outputShares, IDictionary<Shaft, double> cache)
        {
            if (cache.TryGetValue(shaft, out var known)) return known;

            var power = outputShares.TryGetValue(shaft, out var outputPower) ? outputPower : 0.0;
            foreach (var connection in outgoing[shaft])
            {
                power += RequiredPower(connection.DrivenShaft, outgoing, outputShares, cache) / connection.Efficiency;
            }

            if (!IsFinite(power)) throw new InvalidOperationException("The power-flow calculation exceeded the supported numeric range.");
            cache[shaft] = power;
            return power;
        }

        private static (ShaftPowerRow Row, string Reason) BuildShaftRow(Shaft shaft, ShaftSpeedRow speedRow, double powerKw,
            PowerFlowStatus status, string reason)
        {
            if (!speedRow.SpeedRpm.HasValue)
            {
                return (new ShaftPowerRow(shaft.Id, speedRow.IsLinear, null, powerKw, null, null, PowerFlowStatus.Undetermined,
                    "Shaft speed is not determined."), $"Shaft '{shaft.Id}' has power, but its speed is not determined.");
            }

            if (speedRow.IsLinear)
            {
                var speedMetresPerSecond = Math.Abs(speedRow.SpeedRpm.Value) / 60000.0;
                if (speedMetresPerSecond < 1e-12)
                {
                    return (new ShaftPowerRow(shaft.Id, true, speedRow.SpeedRpm, powerKw, null, null, PowerFlowStatus.Undetermined,
                        "Linear speed is zero, so the transmitted force cannot be calculated."),
                        $"Shaft '{shaft.Id}' has zero linear speed; its force is undetermined.");
                }

                var force = powerKw * 1000.0 / speedMetresPerSecond;
                return (new ShaftPowerRow(shaft.Id, true, speedRow.SpeedRpm, powerKw, null, force, status, reason), null);
            }

            if (Math.Abs(speedRow.SpeedRpm.Value) < 1e-12)
            {
                return (new ShaftPowerRow(shaft.Id, false, speedRow.SpeedRpm, powerKw, null, null, PowerFlowStatus.Undetermined,
                    "Rotational speed is zero, so torque cannot be calculated."),
                    $"Shaft '{shaft.Id}' has zero rotational speed; its torque is undetermined.");
            }

            var torqueNm = NewtonMetresPerKwRpm * powerKw / Math.Abs(speedRow.SpeedRpm.Value);
            return (new ShaftPowerRow(shaft.Id, false, speedRow.SpeedRpm, powerKw, torqueNm, null, status, reason), null);
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        private sealed class PowerConnection
        {
            public PowerConnection(Shaft driverShaft, Shaft drivenShaft, double speedFactor, double efficiency)
            {
                DriverShaft = driverShaft;
                DrivenShaft = drivenShaft;
                SpeedFactor = speedFactor;
                Efficiency = efficiency;
            }

            public Shaft DriverShaft { get; }
            public Shaft DrivenShaft { get; }
            public double SpeedFactor { get; }
            public double Efficiency { get; }
        }
    }
}
