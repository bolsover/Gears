using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Analysis
{
    /// <summary>
    /// Calculates an explicitly simplified screening rating using ISO 6336-2/-3 stress equations.
    /// The missing manufacturing, dynamic and lubrication inputs are recorded as factors and assumptions.
    /// </summary>
    public static class Iso6336Calculator
    {
        private const double ToothRootLongLifeCycles = 1.0e10;
        private const double ContactLongLifeCycles = 1.0e10;
        private const double ToothRootReferenceCycles = 3.0e6;
        private const double ContactReferenceCycles = 5.0e7;
        private const double LongLifeFactor = 0.85;
        private const double ReferenceToothRootFormFactor = 1.72;
        private const double ReferenceStressCorrectionFactor = 1.93;

        /// <summary>Rates an external spur, helical or herringbone parallel-axis mesh; unsupported or incomplete pairs are NotRated.</summary>
        public static GearPairRating Rate(GearPairRatingInput input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));

            var relation = input.Relation;
            if (relation == null) return NotRated(null, null, "No gear-mesh relation was supplied.");
            var pairName = relation.Driver.Name + " / " + relation.Driven.Name;

            if (input.Assembly == null) return NotRated(pairName, relation, "No gear assembly was supplied.");
            if (input.DesignCase == null) return NotRated(pairName, relation, "No design case is defined.");
            if (input.PowerFlow == null) return NotRated(pairName, relation, "Power flow is unavailable.");
            if (relation.MeshType != MeshType.Parallel)
            {
                return NotRated(pairName, relation, "Only external parallel-axis spur, helical and herringbone pairs are rated.");
            }

            if (!(relation.Driver is InvoluteGearComponent driver) || !(relation.Driven is InvoluteGearComponent driven))
            {
                return NotRated(pairName, relation, "Only involute gears are supported by this screening calculation.");
            }

            if (driver.IsInternal || driven.IsInternal)
            {
                return NotRated(pairName, relation, "Internal gears are not rated by this release.");
            }

            if (driver.Teeth <= 0 || driven.Teeth <= 0 || driver.Module <= 0.0 || driven.Module <= 0.0 ||
                Math.Abs(driver.Module - driven.Module) > 1e-8 * Math.Max(driver.Module, driven.Module))
            {
                return NotRated(pairName, relation, "The pair has invalid or mismatched tooth geometry.");
            }

            if (!IsFinite(driver.ProfileShift) || !IsFinite(driven.ProfileShift))
            {
                return NotRated(pairName, relation, "A profile shift is not finite, so the tooth-root screening factors cannot be calculated.");
            }

            if (driver.ProfileShift < 0.0 || driven.ProfileShift < 0.0)
            {
                return NotRated(pairName, relation, "Negative profile shifts are not rated because their tooth-root geometry is not modeled.");
            }

            if (Math.Abs(Math.Abs(driver.HelixAngleDeg) - Math.Abs(driven.HelixAngleDeg)) > 1e-6 ||
                driver.IsHerringbone != driven.IsHerringbone)
            {
                return NotRated(pairName, relation, "The helical angles or herringbone forms are incompatible for this screening calculation.");
            }

            var pairData = relation.Result?.PairData;
            if (pairData == null || pairData.IsCrossedAxis || pairData.ContactRatio <= 0.0 || pairData.WorkingPressureAngleRad <= 0.0)
            {
                return NotRated(pairName, relation, "Solved parallel-axis contact geometry is unavailable.");
            }

            var driverMount = input.Assembly.FindMount(driver, out var driverShaft);
            var drivenMount = input.Assembly.FindMount(driven, out var drivenShaft);
            if (driverMount == null || drivenMount == null)
            {
                return NotRated(pairName, relation, "Both gears must be mounted on assembly shafts.");
            }

            var connection = input.PowerFlow.Connections.FirstOrDefault(row =>
                string.Equals(row.DriverShaftId, driverShaft.Id, StringComparison.Ordinal) &&
                string.Equals(row.DrivenShaftId, drivenShaft.Id, StringComparison.Ordinal));
            if (connection?.InputPowerKw == null || connection.OutputPowerKw == null)
            {
                return NotRated(pairName, relation, "The transmitted power through this mesh is undetermined.");
            }

            var pinion = driver.Teeth <= driven.Teeth ? driver : driven;
            var wheel = ReferenceEquals(pinion, driver) ? driven : driver;
            var pinionShaft = ReferenceEquals(pinion, driver) ? driverShaft : drivenShaft;
            var pinionPowerKw = ReferenceEquals(pinion, driver) ? connection.InputPowerKw.Value : connection.OutputPowerKw.Value;
            var speedRow = input.PowerFlow.Shafts.FirstOrDefault(row => string.Equals(row.ShaftId, pinionShaft.Id, StringComparison.Ordinal));
            if (speedRow == null || speedRow.IsLinear || speedRow.Speed == null || Math.Abs(speedRow.Speed.Value) < 1e-9)
            {
                return NotRated(pairName, relation, "The pinion shaft speed is zero or undetermined.");
            }

            if (!(pinionPowerKw > 0.0) || !IsFinite(pinionPowerKw))
            {
                return NotRated(pairName, relation, "Transmitted power must be positive and finite.");
            }

            if (!HasPositiveFinite(input.DesignCase.InputPowerKw) || !HasPositiveFinite(input.DesignCase.RequiredLifeHours) ||
                !HasPositiveFinite(input.DesignCase.ApplicationFactor) || !HasPositiveFinite(input.DesignCase.FaceLoadFactor) ||
                !HasPositiveFinite(input.DesignCase.TransverseLoadFactor) || !HasPositiveFinite(input.DesignCase.TransverseBendingLoadFactor) ||
                !HasPositiveFinite(input.DesignCase.ContactSurfaceFactor) ||
                input.DesignCase.ContactSurfaceFactor > 1.0 || !HasPositiveFinite(input.DesignCase.MinPittingSafety) ||
                !HasPositiveFinite(input.DesignCase.MinBendingSafety) ||
                input.DesignCase.DynamicFactorOverride.HasValue && !HasPositiveFinite(input.DesignCase.DynamicFactorOverride.Value))
            {
                return NotRated(pairName, relation, "One or more design-case factors, safety targets or life inputs are outside the supported positive ranges.");
            }

            if (pinion.AccuracyGrade < 1 || pinion.AccuracyGrade > 12 || wheel.AccuracyGrade < 1 || wheel.AccuracyGrade > 12)
            {
                return NotRated(pairName, relation, "ISO 1328 accuracy grades from 1 through 12 are required for the screening Kv estimate.");
            }

            var pinionMaterial = MaterialLibrary.Find(input.Assembly, pinion.MaterialId);
            var wheelMaterial = MaterialLibrary.Find(input.Assembly, wheel.MaterialId);
            if (!MaterialLibrary.IsRated(pinionMaterial) || !MaterialLibrary.IsRated(wheelMaterial))
            {
                return NotRated(pairName, relation, "A missing, unknown or reference-only material has no sourced strength limits; assign a rated material to both gears.");
            }

            if (!HasPositiveFinite(pinionMaterial.YoungsModulusMpa) || !HasPositiveFinite(wheelMaterial.YoungsModulusMpa) ||
                !HasValidPoissonsRatio(pinionMaterial.PoissonsRatio) || !HasValidPoissonsRatio(wheelMaterial.PoissonsRatio))
            {
                return NotRated(pairName, relation, "Both materials need positive elastic moduli and Poisson ratios between 0 and 0.5 for the contact calculation.");
            }

            var faceWidth = Math.Min(pinion.FaceWidth, wheel.FaceWidth);
            if (!HasPositiveFinite(faceWidth)) return NotRated(pairName, relation, "The effective face width must be positive and finite.");

            var module = pinion.Module;
            var helixAngleRad = Math.Abs(pinion.HelixAngleDeg) * Math.PI / 180.0;
            var normalPressureAngleRad = pinion.PressureAngleDeg * Math.PI / 180.0;
            var workingPressureAngleRad = pairData.WorkingPressureAngleRad;
            var pitchDiameter = pinion.PitchDiameter;
            var ratio = (double)wheel.Teeth / pinion.Teeth;
            var velocityMetresPerSecond = Math.PI * pitchDiameter * Math.Abs(speedRow.Speed.Value) / 60000.0;
            var tangentialForce = pinionPowerKw * 1000.0 / velocityMetresPerSecond;
            if (!HasPositiveFinite(pitchDiameter) || !HasPositiveFinite(ratio) || !HasPositiveFinite(velocityMetresPerSecond) || !HasPositiveFinite(tangentialForce))
            {
                return NotRated(pairName, relation, "The pitch-line velocity or transmitted tangential force is zero or invalid.");
            }

            var herringbone = pinion.IsHerringbone && helixAngleRad > 1e-8;
            var overlapWidth = herringbone ? faceWidth / 2.0 : faceWidth;
            var epsilonAlpha = pairData.ContactRatio - pairData.AxialContactRatio;
            var epsilonBeta = overlapWidth * Math.Sin(helixAngleRad) / (Math.PI * module);
            if (!HasPositiveFinite(epsilonAlpha))
            {
                return NotRated(pairName, relation, "The solved transverse contact ratio is zero or invalid.");
            }

            var zoneFactor = Math.Sqrt(2.0 * Math.Cos(Math.Asin(Math.Sin(helixAngleRad) * Math.Cos(normalPressureAngleRad))) /
                                       (Math.Sin(workingPressureAngleRad) * Math.Cos(Math.Atan(Math.Tan(normalPressureAngleRad) / Math.Cos(helixAngleRad)))));
            var elasticityFactor = CalculateElasticityFactor(pinionMaterial, wheelMaterial);
            var contactRatioFactor = CalculateContactRatioFactor(epsilonAlpha, epsilonBeta);
            var helixContactFactor = Math.Sqrt(Math.Cos(helixAngleRad));
            var singlePairFactor = epsilonBeta >= 1.0 ? 1.0 : 1.06;
            var contactSurfaceFactor = input.DesignCase.ContactSurfaceFactor;
            var sizeFactor = CalculateScreeningSizeFactor(module);
            var qualityGrade = Math.Max(pinion.AccuracyGrade, wheel.AccuracyGrade);
            var dynamicFactor = input.DesignCase.DynamicFactorOverride ?? 1.0 + velocityMetresPerSecond * qualityGrade / 100.0;
            var contactLoadFactor = input.DesignCase.ApplicationFactor * dynamicFactor * input.DesignCase.FaceLoadFactor * input.DesignCase.TransverseLoadFactor;
            var contactStress = zoneFactor * elasticityFactor * contactRatioFactor * helixContactFactor * singlePairFactor *
                                Math.Sqrt(tangentialForce * contactLoadFactor / (pitchDiameter * faceWidth) * (ratio + 1.0) / ratio);

            var bendingWidth = herringbone ? faceWidth / 2.0 : faceWidth;
            var toothHeight = 2.25 * module;
            var widthToHeight = bendingWidth / toothHeight;
            var faceLoadExponent = widthToHeight * widthToHeight / (1.0 + widthToHeight + widthToHeight * widthToHeight);
            var bendingFaceLoadFactor = Math.Pow(input.DesignCase.FaceLoadFactor, faceLoadExponent);
            var bendingLoadFactor = input.DesignCase.ApplicationFactor * dynamicFactor * bendingFaceLoadFactor * input.DesignCase.TransverseBendingLoadFactor;
            var pinionFactors = CalculateBendingFactors(pinion, epsilonBeta, helixAngleRad);
            var wheelFactors = CalculateBendingFactors(wheel, epsilonBeta, helixAngleRad);
            var pinionRootStress = tangentialForce / (faceWidth * module) * pinionFactors.Form * pinionFactors.Stress * pinionFactors.Helix * bendingLoadFactor;
            var wheelRootStress = tangentialForce / (faceWidth * module) * wheelFactors.Form * wheelFactors.Stress * wheelFactors.Helix * bendingLoadFactor;

            var pinionRpm = Math.Abs(speedRow.Speed.Value);
            var wheelRpm = pinionRpm * pinion.Teeth / wheel.Teeth;
            var pinionCycles = pinionRpm * 60.0 * input.DesignCase.RequiredLifeHours;
            var wheelCycles = wheelRpm * 60.0 * input.DesignCase.RequiredLifeHours;
            var pinionContactLife = LifeFactor(pinionCycles, ContactReferenceCycles, ContactLongLifeCycles);
            var wheelContactLife = LifeFactor(wheelCycles, ContactReferenceCycles, ContactLongLifeCycles);
            var pinionBendingLife = LifeFactor(pinionCycles, ToothRootReferenceCycles, ToothRootLongLifeCycles);
            var wheelBendingLife = LifeFactor(wheelCycles, ToothRootReferenceCycles, ToothRootLongLifeCycles);
            var pinionIdler = IsIdler(input.Assembly, pinion);
            var wheelIdler = IsIdler(input.Assembly, wheel);
            const double toothRootStaticFactor = 2.0;
            const double idlerBendingLimitFactor = 0.7;

            var pinionContactSafety = pinionMaterial.ContactStressLimitMpa.Value * pinionContactLife * contactSurfaceFactor * sizeFactor / contactStress;
            var wheelContactSafety = wheelMaterial.ContactStressLimitMpa.Value * wheelContactLife * contactSurfaceFactor * sizeFactor / contactStress;
            var pinionBendingSafety = pinionMaterial.BendingStressLimitMpa.Value * toothRootStaticFactor * pinionBendingLife * sizeFactor *
                (pinionIdler ? idlerBendingLimitFactor : 1.0) / pinionRootStress;
            var wheelBendingSafety = wheelMaterial.BendingStressLimitMpa.Value * toothRootStaticFactor * wheelBendingLife * sizeFactor *
                (wheelIdler ? idlerBendingLimitFactor : 1.0) / wheelRootStress;

            var minimumMargin = Math.Min(
                Math.Min(pinionContactSafety / input.DesignCase.MinPittingSafety, wheelContactSafety / input.DesignCase.MinPittingSafety),
                Math.Min(pinionBendingSafety / input.DesignCase.MinBendingSafety, wheelBendingSafety / input.DesignCase.MinBendingSafety));
            var status = minimumMargin >= 1.0
                ? GearPairRatingStatus.Pass
                : minimumMargin >= 0.9
                    ? GearPairRatingStatus.Marginal
                    : GearPairRatingStatus.Fail;
            var governingGearId = GoverningGearId(pinion.Id, wheel.Id, pinionContactSafety / input.DesignCase.MinPittingSafety,
                wheelContactSafety / input.DesignCase.MinPittingSafety, pinionBendingSafety / input.DesignCase.MinBendingSafety,
                wheelBendingSafety / input.DesignCase.MinBendingSafety);

            var factors = BuildFactors(input, pinionMaterial, wheelMaterial, tangentialForce, velocityMetresPerSecond,
                ratio, epsilonAlpha, epsilonBeta, zoneFactor, elasticityFactor, contactRatioFactor, helixContactFactor, singlePairFactor,
                contactLoadFactor, dynamicFactor, bendingFaceLoadFactor, bendingLoadFactor, pinionFactors, wheelFactors,
                pinionContactLife, wheelContactLife, pinionBendingLife, wheelBendingLife, contactSurfaceFactor, sizeFactor,
                toothRootStaticFactor, pinionIdler, wheelIdler, contactStress, pinionRootStress, wheelRootStress,
                pinionContactSafety, wheelContactSafety, pinionBendingSafety, wheelBendingSafety, input.DesignCase);

            return new GearPairRating(pairName, pinion.Id, wheel.Id, status,
                "Screening result only: see each factor's origin and verify all manufacturing, lubrication and load-distribution assumptions before design release.",
                governingGearId, tangentialForce, contactStress, pinionContactSafety, wheelContactSafety,
                pinionRootStress, wheelRootStress, pinionBendingSafety, wheelBendingSafety, factors);
        }

        private static List<RatingFactor> BuildFactors(GearPairRatingInput input, GearMaterial pinionMaterial, GearMaterial wheelMaterial,
            double tangentialForce, double velocity, double ratio,
            double epsilonAlpha, double epsilonBeta, double zoneFactor, double elasticityFactor, double contactRatioFactor,
            double helixContactFactor, double singlePairFactor, double contactLoadFactor, double dynamicFactor,
            double bendingFaceLoadFactor, double bendingLoadFactor, BendingFactors pinionFactors, BendingFactors wheelFactors,
            double pinionContactLife, double wheelContactLife, double pinionBendingLife, double wheelBendingLife,
            double contactSurfaceFactor, double sizeFactor, double toothRootStaticFactor, bool pinionIdler, bool wheelIdler,
            double contactStress, double pinionRootStress, double wheelRootStress, double pinionContactSafety,
            double wheelContactSafety, double pinionBendingSafety, double wheelBendingSafety, DesignCase designCase)
        {
            var factors = new List<RatingFactor>();
            Add(factors, "Pair", "Ft", tangentialForce, "N", "Power at the pinion divided by pitch-line velocity; F = P / v.");
            Add(factors, "Pair", "v", velocity, "m/s", "Reference pitch-line velocity, pi * d * n / 60000.");
            Add(factors, "Pair", "u", ratio, "-", "Wheel teeth / pinion teeth.");
            Add(factors, "Pair", "epsilon-alpha", epsilonAlpha, "-", "Solved transverse contact ratio from the gear-pair geometry.");
            Add(factors, "Pair", "epsilon-beta", epsilonBeta, "-", "Overlap ratio from effective face width; herringbone uses one half-width.");
            Add(factors, "Pair", "KA", designCase.ApplicationFactor, "-", "Design-case application factor; user supplied.");
            Add(factors, "Pair", "Kv", dynamicFactor, "-", designCase.DynamicFactorOverride.HasValue
                ? "User-supplied override; the standard dynamic methods require mesh stiffness, resonance and manufacturing-deviation data."
                : "Screening estimate Kv = 1 + v * ISO 1328 grade / 100; not a full ISO 6336-1 dynamic-factor method.");
            Add(factors, "Pair", "KH-beta", designCase.FaceLoadFactor, "-",
                "Design-case face-load factor; default is an editable assumption because shaft deflection and alignment are not modeled.");
            Add(factors, "Pair", "KH-alpha", designCase.TransverseLoadFactor, "-", "Design-case transverse-load factor; default 1.25 is an editable screening assumption.");
            Add(factors, "Pair", "KH", contactLoadFactor, "-", "KA * Kv * KH-beta * KH-alpha.");
            Add(factors, "Pair", "KF-beta", bendingFaceLoadFactor, "-", "Screening conversion KH-beta^(b/h exponent); h = 2.25 mn and herringbone uses one helix half-width.");
            Add(factors, "Pair", "KF-alpha", designCase.TransverseBendingLoadFactor, "-",
                "User-supplied editable screening factor; ISO 6336-1 does not require it to equal KH-alpha.");
            Add(factors, "Pair", "KF", bendingLoadFactor, "-", "KA * Kv * KF-beta * KF-alpha.");
            Add(factors, "Pair", "ZH", zoneFactor, "-", "ISO 6336-2:2019 zone-factor equation using working pressure angle and base helix angle.");
            Add(factors, "Pair", "ZE", elasticityFactor, "MPa^0.5", "ISO 6336-2 Hertz elastic coefficient from both material moduli and Poisson ratios.");
            Add(factors, "Pair", "Z-epsilon", contactRatioFactor, "-", "ISO 6336-2 contact-ratio equations; linear interpolation is used for partial overlap.");
            Add(factors, "Pair", "Z-beta", helixContactFactor, "-", "ISO 6336-2:2019 helix factor sqrt(cos(beta)).");
            Add(factors, "Pair", "ZB/ZD", singlePairFactor, "-",
                "Screening single-pair contact allowance: 1.06 for spur/partial overlap and 1.0 for full overlap; not solved from ISO 6336-2 geometry.");
            Add(factors, "Pair", "Z-surface", contactSurfaceFactor, "-",
                "User design-case composite ZL * Zv * ZR; default 0.85 is an editable screening assumption for unknown oil and flank finish.");
            Add(factors, "Pair", "ZX/YX", sizeFactor, "-", "Conservative screening size reduction; ISO material-specific size-factor curves are not modeled.");
            Add(factors, "Pair", "YST", toothRootStaticFactor, "-", "ISO 6336-3 reference tooth-root static factor for the screening safety-factor equation.");
            Add(factors, "Pinion", "YF", pinionFactors.Form, "-",
                "Screening curve adjusted for virtual tooth count with a 20-tooth-reference floor; positive profile-shift benefit is not credited and actual hob/root geometry is not solved.");
            Add(factors, "Wheel", "YF", wheelFactors.Form, "-",
                "Screening curve adjusted for virtual tooth count with a 20-tooth-reference floor; positive profile-shift benefit is not credited and actual hob/root geometry is not solved.");
            Add(factors, "Pinion", "YS", pinionFactors.Stress, "-", "Screening baseline; root-fillet/tool geometry is an assumption and is not generated from the gear profile.");
            Add(factors, "Wheel", "YS", wheelFactors.Stress, "-", "Screening baseline; root-fillet/tool geometry is an assumption and is not generated from the gear profile.");
            Add(factors, "Pinion", "Y-epsilon", pinionFactors.ContactRatio, "-",
                "Unity screening value; the standard's contact-ratio-dependent root load-sharing factor is not modeled.");
            Add(factors, "Wheel", "Y-epsilon", wheelFactors.ContactRatio, "-",
                "Unity screening value; the standard's contact-ratio-dependent root load-sharing factor is not modeled.");
            Add(factors, "Pinion", "Y-beta", pinionFactors.Helix, "-", "ISO 6336-3:2019 helical factor equation; herringbone overlap uses one helix half-width.");
            Add(factors, "Wheel", "Y-beta", wheelFactors.Helix, "-", "ISO 6336-3:2019 helical factor equation; herringbone overlap uses one helix half-width.");
            Add(factors, "Pinion", "ZNT", pinionContactLife, "-",
                "Conservative log interpolation from 1.0 at 5e7 cycles to 0.85 at 1e10 cycles; no finite-life benefit below the reference knee.");
            Add(factors, "Wheel", "ZNT", wheelContactLife, "-",
                "Conservative log interpolation from 1.0 at 5e7 cycles to 0.85 at 1e10 cycles; no finite-life benefit below the reference knee.");
            Add(factors, "Pinion", "YNT", pinionBendingLife, "-",
                "Conservative log interpolation from 1.0 at 3e6 cycles to 0.85 at 1e10 cycles; no finite-life benefit below the reference knee.");
            Add(factors, "Wheel", "YNT", wheelBendingLife, "-",
                "Conservative log interpolation from 1.0 at 3e6 cycles to 0.85 at 1e10 cycles; no finite-life benefit below the reference knee.");
            Add(factors, "Pinion", "sigmaHlim", pinionMaterial.ContactStressLimitMpa.Value, "MPa", pinionMaterial.StrengthSource);
            Add(factors, "Wheel", "sigmaHlim", wheelMaterial.ContactStressLimitMpa.Value, "MPa", wheelMaterial.StrengthSource);
            Add(factors, "Pinion", "sigmaFlim", pinionMaterial.BendingStressLimitMpa.Value, "MPa", pinionMaterial.StrengthSource);
            Add(factors, "Wheel", "sigmaFlim", wheelMaterial.BendingStressLimitMpa.Value, "MPa", wheelMaterial.StrengthSource);
            Add(factors, "Pinion", "E/nu", pinionMaterial.YoungsModulusMpa.Value,
                "MPa; nu=" + pinionMaterial.PoissonsRatio.Value.ToString("0.###", CultureInfo.InvariantCulture),
                pinionMaterial.ElasticitySource ?? "User-supplied elastic properties.");
            Add(factors, "Wheel", "E/nu", wheelMaterial.YoungsModulusMpa.Value,
                "MPa; nu=" + wheelMaterial.PoissonsRatio.Value.ToString("0.###", CultureInfo.InvariantCulture),
                wheelMaterial.ElasticitySource ?? "User-supplied elastic properties.");
            Add(factors, "Pair", "sigmaH", contactStress, "MPa", "Calculated ISO 6336-2 screening contact stress.");
            Add(factors, "Pinion", "sigmaF", pinionRootStress, "MPa", "Calculated ISO 6336-3 screening tooth-root stress.");
            Add(factors, "Wheel", "sigmaF", wheelRootStress, "MPa", "Calculated ISO 6336-3 screening tooth-root stress.");
            Add(factors, "Pinion", "SH", pinionContactSafety, "-", "sigmaHlim * ZNT * Z-surface * ZX / sigmaH.");
            Add(factors, "Wheel", "SH", wheelContactSafety, "-", "sigmaHlim * ZNT * Z-surface * ZX / sigmaH.");
            Add(factors, "Pinion", "SF", pinionBendingSafety, "-", "sigmaFlim * YST * YNT * YX / sigmaF; idler teeth use the stated screening reduction.");
            Add(factors, "Wheel", "SF", wheelBendingSafety, "-", "sigmaFlim * YST * YNT * YX / sigmaF; idler teeth use the stated screening reduction.");
            Add(factors, "Pinion", "Idler limit", pinionIdler ? 0.7 : 1.0, "-", "Screening assumption: 0.7 bending-limit multiplier when teeth bend in both directions.");
            Add(factors, "Wheel", "Idler limit", wheelIdler ? 0.7 : 1.0, "-", "Screening assumption: 0.7 bending-limit multiplier when teeth bend in both directions.");
            Add(factors, "Pair", "SH-min", input.DesignCase.MinPittingSafety, "-", "User design-case pitting safety target.");
            Add(factors, "Pair", "SF-min", input.DesignCase.MinBendingSafety, "-", "User design-case bending safety target.");
            return factors;
        }

        private static BendingFactors CalculateBendingFactors(InvoluteGearComponent gear, double epsilonBeta, double helixAngleRad)
        {
            var cosine = Math.Cos(helixAngleRad);
            var virtualTeeth = gear.Teeth / (cosine * cosine * cosine);
            var formEstimate = ReferenceToothRootFormFactor + 5.4 * (1.0 / virtualTeeth - 1.0 / 20.0);
            var form = Math.Max(ReferenceToothRootFormFactor, formEstimate);
            var rootFilletRatio = gear.RootFillet == RootFilletType.Radius ? 0.38 : 0.36;
            var stress = ReferenceStressCorrectionFactor * Math.Pow(0.36 / rootFilletRatio, 0.1);
            var helix = (1.0 - Math.Min(1.0, epsilonBeta) * Math.Min(Math.Abs(gear.HelixAngleDeg), 30.0) / 120.0) /
                        (cosine * cosine * cosine);
            return new BendingFactors(form, stress, 1.0, helix);
        }

        private static double CalculateElasticityFactor(GearMaterial first, GearMaterial second)
        {
            var compliance = (1.0 - Math.Pow(first.PoissonsRatio.Value, 2.0)) / first.YoungsModulusMpa.Value +
                             (1.0 - Math.Pow(second.PoissonsRatio.Value, 2.0)) / second.YoungsModulusMpa.Value;
            return Math.Sqrt(1.0 / (Math.PI * compliance));
        }

        private static double CalculateContactRatioFactor(double epsilonAlpha, double epsilonBeta)
        {
            var spur = epsilonAlpha <= 2.0 ? Math.Sqrt((4.0 - epsilonAlpha) / 3.0) : Math.Sqrt(1.0 / epsilonAlpha);
            if (epsilonBeta <= 0.0) return spur;

            var fullOverlap = Math.Sqrt(1.0 / epsilonAlpha);
            var overlap = Math.Min(epsilonBeta, 1.0);
            return spur * (1.0 - overlap) + fullOverlap * overlap;
        }

        private static double CalculateScreeningSizeFactor(double module)
            => module <= 5.0 ? 1.0 : Math.Sqrt(5.0 / module);

        private static double LifeFactor(double cycles, double knee, double longLife)
        {
            if (cycles <= knee) return 1.0;
            if (cycles >= longLife) return LongLifeFactor;

            var progress = Math.Log10(cycles / knee) / Math.Log10(longLife / knee);
            return 1.0 - (1.0 - LongLifeFactor) * progress;
        }

        private static bool IsIdler(GearAssembly assembly, GearComponent gear)
            => assembly.Relations.Any(relation => ReferenceEquals(relation.Driver, gear)) &&
               assembly.Relations.Any(relation => ReferenceEquals(relation.Driven, gear));

        private static string GoverningGearId(string pinionId, string wheelId, double pinionContactMargin,
            double wheelContactMargin, double pinionBendingMargin, double wheelBendingMargin)
        {
            var pinionMargin = Math.Min(pinionContactMargin, pinionBendingMargin);
            var wheelMargin = Math.Min(wheelContactMargin, wheelBendingMargin);
            return pinionMargin <= wheelMargin ? pinionId : wheelId;
        }

        private static GearPairRating NotRated(string pairName, GearMeshRelation relation, string reason)
        {
            return new GearPairRating(pairName,
                relation?.Driver?.Id,
                relation?.Driven?.Id,
                GearPairRatingStatus.NotRated,
                reason,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                Array.Empty<RatingFactor>());
        }

        private static void Add(List<RatingFactor> factors, string member, string symbol, double value, string units, string origin)
            => factors.Add(new RatingFactor(member, symbol, value, units, origin));

        private static bool HasPositiveFinite(double? value)
            => value.HasValue && value.Value > 0.0 && IsFinite(value.Value);

        private static bool HasValidPoissonsRatio(double? value)
            => value.HasValue && value.Value >= 0.0 && value.Value < 0.5 && IsFinite(value.Value);

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        private sealed class BendingFactors
        {
            public BendingFactors(double form, double stress, double contactRatio, double helix)
            {
                Form = form;
                Stress = stress;
                ContactRatio = contactRatio;
                Helix = helix;
            }

            public double Form { get; }
            public double Stress { get; }
            public double ContactRatio { get; }
            public double Helix { get; }
        }
    }
}