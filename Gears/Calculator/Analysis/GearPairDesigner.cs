using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Analysis
{
    /// <summary>Searches standard module, tooth-count, helix-angle and face-width combinations using the train's screening calculator.</summary>
    public static class GearPairDesigner
    {
        private const double SteelDensityKgPerCubicMetre = 7850.0;
        private const double CastIronDensityKgPerCubicMetre = 7200.0;
        private const double PressureAngleDeg = 20.0;
        private const double MaximumHelixAngleDeg = 45.0;

        public static GearPairSearchResult Search(GearPairRequirements requirements, CancellationToken cancellation)
        {
            if (requirements == null) throw new ArgumentNullException(nameof(requirements));
            Validate(requirements);

            var material = MaterialLibrary.Find(null, requirements.MaterialId);
            if (!MaterialLibrary.IsRated(material) || !HasElasticProperties(material))
            {
                throw new ArgumentException("The selected material does not contain the sourced strength and elastic properties required for screening.",
                    nameof(requirements));
            }

            var designCase = CreateDesignCase(requirements);
            var candidates = new List<GearPairCandidate>();
            var rejections = new Dictionary<string, int>(StringComparer.Ordinal);
            var density = requirements.MaterialId == MaterialLibrary.NodularCastIronId
                ? CastIronDensityKgPerCubicMetre
                : SteelDensityKgPerCubicMetre;
            var modules = requirements.StandardModulesMm.Distinct().OrderBy(value => value).ToArray();
            var helixAngles = requirements.StandardHelixAnglesDeg.Distinct().OrderBy(value => value).ToArray();
            var widthMultipliers = requirements.FaceWidthModuleMultipliers.Distinct().OrderBy(value => value).ToArray();

            foreach (var module in modules)
            {
                foreach (var helixAngle in helixAngles)
                {
                    cancellation.ThrowIfCancellationRequested();
                    for (var pinionTeeth = requirements.MinPinionTeeth; pinionTeeth <= requirements.MaxPinionTeeth; pinionTeeth++)
                    {
                        cancellation.ThrowIfCancellationRequested();
                        var wheelMin = Math.Max(pinionTeeth,
                            (int)Math.Ceiling(pinionTeeth * requirements.TargetRatio * (1.0 - requirements.RatioTolerancePercent / 100.0)));
                        var wheelMax = Math.Min(requirements.MaxWheelTeeth,
                            (int)Math.Floor(pinionTeeth * requirements.TargetRatio * (1.0 + requirements.RatioTolerancePercent / 100.0)));
                        if (wheelMin > wheelMax)
                        {
                            Reject(rejections, "No tooth-count combination within ratio tolerance");
                            continue;
                        }

                        for (var wheelTeeth = wheelMin; wheelTeeth <= wheelMax; wheelTeeth++)
                        {
                            cancellation.ThrowIfCancellationRequested();
                            var virtualPinionTeeth = pinionTeeth / Math.Pow(Math.Cos(ToRadians(helixAngle)), 3.0);
                            var virtualWheelTeeth = wheelTeeth / Math.Pow(Math.Cos(ToRadians(helixAngle)), 3.0);
                            var minimumVirtualTeeth = 2.0 / Math.Pow(Math.Sin(ToRadians(PressureAngleDeg)), 2.0);
                            if (virtualPinionTeeth < minimumVirtualTeeth || virtualWheelTeeth < minimumVirtualTeeth)
                            {
                                Reject(rejections, "Potential undercut at the zero-shift full-depth tooth form");
                                continue;
                            }

                            var ratio = wheelTeeth / (double)pinionTeeth;
                            var ratioError = Math.Abs(ratio - requirements.TargetRatio) / requirements.TargetRatio * 100.0;
                            foreach (var widthMultiplier in widthMultipliers)
                            {
                                cancellation.ThrowIfCancellationRequested();
                                var faceWidth = module * widthMultiplier;
                                var transverseModule = module / Math.Cos(ToRadians(helixAngle));
                                var pinionPitchDiameter = transverseModule * pinionTeeth;
                                var widthRatio = faceWidth / pinionPitchDiameter;
                                if (widthRatio < requirements.MinimumFaceWidthToDiameterRatio ||
                                    widthRatio > requirements.MaximumFaceWidthToDiameterRatio)
                                {
                                    Reject(rejections, "Face-width-to-pinion-diameter ratio outside the requested range");
                                    continue;
                                }

                                var assembly = BuildAssembly(module, pinionTeeth, wheelTeeth, faceWidth, helixAngle,
                                    requirements.MaterialId, designCase);
                                var relation = assembly.Relations[0];
                                var contactRatio = relation.Result.PairData.ContactRatio + relation.Result.PairData.AxialContactRatio;
                                if (contactRatio < requirements.MinimumContactRatio)
                                {
                                    Reject(rejections, "Contact ratio below the requested minimum");
                                    continue;
                                }

                                var powerFlow = PowerFlowAnalyzer.Analyze(assembly, designCase, assembly.Shafts[0]);
                                var rating = Iso6336Calculator.Rate(new GearPairRatingInput(assembly, relation, powerFlow, designCase));
                                if (rating.Status != GearPairRatingStatus.Pass)
                                {
                                    Reject(rejections, rating.Status == GearPairRatingStatus.NotRated
                                        ? "Pair not rated by the screening calculator"
                                        : "Pitting or bending safety target not met");
                                    continue;
                                }

                                var centreDistance = relation.Result.PairData.WorkingCentreDistance;
                                var estimatedMass = EstimateMassKg(module, pinionTeeth, wheelTeeth, faceWidth, helixAngle, density);
                                var candidate = new GearPairCandidate(module, pinionTeeth, wheelTeeth, faceWidth, helixAngle,
                                    centreDistance, ratio, ratioError, contactRatio, estimatedMass, requirements.MaterialId, designCase, rating);
                                AddRankedCandidate(candidates, candidate, requirements);
                            }
                        }
                    }
                }
            }

            cancellation.ThrowIfCancellationRequested();
            candidates.Sort((first, second) => Compare(first, second, requirements.RankingCriterion));
            return new GearPairSearchResult(candidates.ToArray(), new Dictionary<string, int>(rejections, StringComparer.Ordinal));
        }

        private static GearAssembly BuildAssembly(double module, int pinionTeeth, int wheelTeeth, double faceWidth,
            double helixAngle, string materialId, DesignCase designCase)
        {
            var assembly = new GearAssembly { DesignCase = Copy(designCase) };
            var pinion = new InvoluteGearComponent("Pinion z" + pinionTeeth)
            {
                Module = module,
                Teeth = pinionTeeth,
                FaceWidth = faceWidth,
                HelixAngleDeg = helixAngle,
                HelicalDirection = "R",
                MaterialId = materialId
            };
            var wheel = new InvoluteGearComponent("Wheel z" + wheelTeeth)
            {
                Module = module,
                Teeth = wheelTeeth,
                FaceWidth = faceWidth,
                HelixAngleDeg = helixAngle,
                HelicalDirection = "L",
                MaterialId = materialId
            };

            var inputShaft = assembly.AddShaft(new Shaft("Input shaft"));
            inputShaft.Mount(pinion);
            var outputShaft = assembly.AddShaft(new Shaft("Output shaft"));
            outputShaft.Mount(wheel);
            assembly.AddRelation(pinion, wheel, MeshType.Parallel);
            assembly.Solve();
            return assembly;
        }

        private static void AddRankedCandidate(List<GearPairCandidate> candidates, GearPairCandidate candidate,
            GearPairRequirements requirements)
        {
            if (candidates.Count < requirements.MaximumResults)
            {
                candidates.Add(candidate);
                return;
            }

            var worstIndex = 0;
            for (var i = 1; i < candidates.Count; i++)
            {
                if (Compare(candidates[i], candidates[worstIndex], requirements.RankingCriterion) > 0) worstIndex = i;
            }

            if (Compare(candidate, candidates[worstIndex], requirements.RankingCriterion) < 0) candidates[worstIndex] = candidate;
        }

        private static int Compare(GearPairCandidate first, GearPairCandidate second, GearPairRankingCriterion criterion)
        {
            var firstPrimary = criterion == GearPairRankingCriterion.EstimatedMass ? first.EstimatedMassKg : first.CentreDistanceMm;
            var secondPrimary = criterion == GearPairRankingCriterion.EstimatedMass ? second.EstimatedMassKg : second.CentreDistanceMm;
            var order = firstPrimary.CompareTo(secondPrimary);
            if (order != 0) return order;
            order = first.RatioErrorPercent.CompareTo(second.RatioErrorPercent);
            if (order != 0) return order;
            order = first.ModuleMm.CompareTo(second.ModuleMm);
            if (order != 0) return order;
            order = first.PinionTeeth.CompareTo(second.PinionTeeth);
            return order != 0 ? order : first.HelixAngleDeg.CompareTo(second.HelixAngleDeg);
        }

        private static double EstimateMassKg(double module, int pinionTeeth, int wheelTeeth, double faceWidth,
            double helixAngleDeg, double densityKgPerCubicMetre)
        {
            var transverseModule = module / Math.Cos(ToRadians(helixAngleDeg));
            var pinionOutsideDiameter = transverseModule * pinionTeeth + 2.0 * module;
            var wheelOutsideDiameter = transverseModule * wheelTeeth + 2.0 * module;
            var volumeCubicMillimetres = Math.PI / 4.0 * faceWidth *
                                         (pinionOutsideDiameter * pinionOutsideDiameter + wheelOutsideDiameter * wheelOutsideDiameter);
            return volumeCubicMillimetres * densityKgPerCubicMetre / 1.0e9;
        }

        private static DesignCase CreateDesignCase(GearPairRequirements requirements)
        {
            return new DesignCase
            {
                InputPowerKw = requirements.InputPowerKw,
                InputSpeedRpm = requirements.InputSpeedRpm,
                ApplicationFactor = requirements.ApplicationFactor,
                RequiredLifeHours = requirements.RequiredLifeHours,
                FaceLoadFactor = requirements.FaceLoadFactor,
                TransverseLoadFactor = requirements.TransverseLoadFactor,
                TransverseBendingLoadFactor = requirements.TransverseBendingLoadFactor,
                ContactSurfaceFactor = requirements.ContactSurfaceFactor,
                DynamicFactorOverride = requirements.DynamicFactorOverride,
                MinPittingSafety = requirements.MinPittingSafety,
                MinBendingSafety = requirements.MinBendingSafety
            };
        }

        private static DesignCase Copy(DesignCase value)
        {
            return new DesignCase
            {
                InputPowerKw = value.InputPowerKw,
                InputSpeedRpm = value.InputSpeedRpm,
                ApplicationFactor = value.ApplicationFactor,
                RequiredLifeHours = value.RequiredLifeHours,
                FaceLoadFactor = value.FaceLoadFactor,
                TransverseLoadFactor = value.TransverseLoadFactor,
                TransverseBendingLoadFactor = value.TransverseBendingLoadFactor,
                ContactSurfaceFactor = value.ContactSurfaceFactor,
                DynamicFactorOverride = value.DynamicFactorOverride,
                MinPittingSafety = value.MinPittingSafety,
                MinBendingSafety = value.MinBendingSafety
            };
        }

        private static bool HasElasticProperties(GearMaterial material)
            => material.YoungsModulusMpa.HasValue && material.YoungsModulusMpa.Value > 0.0 &&
               material.PoissonsRatio.HasValue && material.PoissonsRatio.Value >= 0.0 && material.PoissonsRatio.Value < 0.5;

        private static void Validate(GearPairRequirements requirements)
        {
            if (!IsFinite(requirements.TargetRatio) || requirements.TargetRatio < 1.0)
                throw new ArgumentOutOfRangeException(nameof(requirements), "Target ratio must be finite and at least 1:1.");
            if (!IsFinite(requirements.RatioTolerancePercent) || requirements.RatioTolerancePercent < 0.0 || requirements.RatioTolerancePercent > 100.0)
                throw new ArgumentOutOfRangeException(nameof(requirements), "Ratio tolerance must be between 0 and 100 percent.");
            if (!IsPositiveFinite(requirements.InputPowerKw) || !IsPositiveFinite(requirements.InputSpeedRpm))
                throw new ArgumentOutOfRangeException(nameof(requirements), "Input power and speed must both be finite and positive.");
            if (!IsPositiveFinite(requirements.ApplicationFactor) || !IsPositiveFinite(requirements.RequiredLifeHours) ||
                !IsPositiveFinite(requirements.FaceLoadFactor) || !IsPositiveFinite(requirements.TransverseLoadFactor) ||
                !IsPositiveFinite(requirements.TransverseBendingLoadFactor) || !IsPositiveFinite(requirements.ContactSurfaceFactor) ||
                !IsPositiveFinite(requirements.MinPittingSafety) || !IsPositiveFinite(requirements.MinBendingSafety))
                throw new ArgumentOutOfRangeException(nameof(requirements), "Load factors, life and target safety factors must be finite and positive.");
            if (requirements.DynamicFactorOverride.HasValue && !IsPositiveFinite(requirements.DynamicFactorOverride.Value))
                throw new ArgumentOutOfRangeException(nameof(requirements), "A dynamic-factor override must be finite and positive.");
            if (requirements.MinPinionTeeth < 1 || requirements.MaxPinionTeeth < requirements.MinPinionTeeth ||
                requirements.MaxWheelTeeth < requirements.MinPinionTeeth)
                throw new ArgumentOutOfRangeException(nameof(requirements), "Tooth-count limits are inconsistent.");
            if (!IsPositiveFinite(requirements.MinimumContactRatio) ||
                !IsPositiveFinite(requirements.MinimumFaceWidthToDiameterRatio) ||
                !IsPositiveFinite(requirements.MaximumFaceWidthToDiameterRatio) ||
                requirements.MaximumFaceWidthToDiameterRatio <= requirements.MinimumFaceWidthToDiameterRatio)
                throw new ArgumentOutOfRangeException(nameof(requirements), "Contact-ratio and face-width limits are inconsistent.");
            if (requirements.MaximumResults < 1) throw new ArgumentOutOfRangeException(nameof(requirements), "At least one result must be requested.");
            if (requirements.RankingCriterion != GearPairRankingCriterion.CentreDistance &&
                requirements.RankingCriterion != GearPairRankingCriterion.EstimatedMass)
                throw new ArgumentOutOfRangeException(nameof(requirements), "The ranking criterion is not supported.");
            if (string.IsNullOrWhiteSpace(requirements.MaterialId)) throw new ArgumentException("A rated material must be selected.", nameof(requirements));
            if (requirements.StandardModulesMm == null || requirements.StandardModulesMm.Count == 0 ||
                requirements.StandardModulesMm.Any(value => !IsPositiveFinite(value)))
                throw new ArgumentException("At least one positive standard module is required.", nameof(requirements));
            if (requirements.StandardHelixAnglesDeg == null || requirements.StandardHelixAnglesDeg.Count == 0 ||
                requirements.StandardHelixAnglesDeg.Any(value => !IsFinite(value) || value < 0.0 || value > MaximumHelixAngleDeg))
                throw new ArgumentException("Helix angles must be between zero and 45 degrees.", nameof(requirements));
            if (requirements.FaceWidthModuleMultipliers == null || requirements.FaceWidthModuleMultipliers.Count == 0 ||
                requirements.FaceWidthModuleMultipliers.Any(value => value < 1))
                throw new ArgumentException("At least one positive face-width multiplier is required.", nameof(requirements));
        }

        private static void Reject(IDictionary<string, int> rejections, string reason)
        {
            rejections.TryGetValue(reason, out var count);
            rejections[reason] = count + 1;
        }

        private static bool IsPositiveFinite(double value) => value > 0.0 && IsFinite(value);
        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
    }
}
