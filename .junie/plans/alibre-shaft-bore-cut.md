---
sessionId: session-261229-131351-1or1
---

# Requirements

### Overview & Goals
Turn Gears from a geometry and CAD export tool into one that also answers the engineer's main question: **will this gear train carry the load, and can I show why?**

The first paid release adds power flow, materials, ISO 6336 strength ratings, a calculation report and a design assistant. Geometry and Alibre export are already strong and stay as they are.

### Review Findings
| Area | Today | Gap for a professional user |
|---|---|---|
| Geometry and drives | Spur, helical, internal, rack, bevel, hypoid, worm, cycloidal, planetary, belts, chains | None that blocks this release |
| Speeds | `GearTrainAnalyzer` follows gear meshes | Belts and chains are ignored, so their shafts are reported as unconnected |
| Loads and strength | None | No torque, power, stress, safety factor or life |
| Materials | None | No strength data on gears |
| Output | Alibre, STL and OBJ | No calculation report found |
| Files | JSON geometry | The input speed is not saved, so results cannot be reproduced |
| Shafts | Diameter, length and gear positions | No bearings, material or strength check |
| Editing safety | Save and load | No undo or unsaved-changes prompt found |

### Scope
**In scope**
- Speed, torque and power through gears, belts and chains.
- A material library with user-defined materials.
- Pitting and tooth root bending ratings, based on ISO 6336, for external parallel-axis spur, helical and herringbone pairs.
- A calculation report that can be saved as HTML and printed, including to PDF through a Windows PDF printer.
- A design assistant for a single external spur or helical pair.

**Out of scope for this release** (see the Roadmap)
- Shaft and bearing checks, undo and autosave.
- Power flow through planetary sets, which keep their current speed report.
- Ratings for internal, planetary, rack, crossed, bevel, hypoid, worm and cycloidal gears, and capacity checks for belts and chains.
- AGMA ratings, scuffing, micropitting and certification claims.
- Any change to tooth generation or Alibre export.

### User Stories
- As a design engineer, I want to enter power and speed and see the torque on every shaft, so that I can size the drive.
- As a design engineer, I want pitting and bending safety factors for each pair, so that I know which gear fails first.
- As a consultant, I want a report that lists inputs, factors and assumptions, so that my work can be checked.
- As an occasional gear designer, I want ranked candidates for a target ratio and power, so that I start from a workable design.

### Functional Requirements
1. **Design case:** the user sets input power, input speed, application factor, required life and target safety factors. They are saved with the train.
2. **Power flow:** each shaft shows speed, torque and power. Power is divided between output shafts by an editable share, equal by default. Closed power loops are reported as undetermined, not guessed.
3. **Materials:** each gear has a material and an ISO 1328 accuracy grade. Custom materials travel with the saved file.
4. **Ratings:** each supported pair shows contact stress, root stress, both safety factors and pass, marginal or fail. The governing gear is highlighted.
5. **Unsupported pairs** show "Not rated" with the reason. They never appear as passed.
6. **Report:** it contains the project details, inputs, geometry, every factor, results, warnings, assumptions and the program version.
7. **Design assistant:** it lists candidates that meet the ratio tolerance and safety targets, ranked by size or mass. The chosen pair can be added as a new train.
8. **Existing files** load unchanged. Without a design case, no ratings are shown.

### Non-Functional Requirements
- Ratings are described as "based on ISO 6336", with simplifications listed. An engineer remains responsible for the design.
- Calculations do not depend on the UI or Alibre.
- The design assistant can be cancelled and does not freeze the window.

# Technical Design

### Current Implementation
- `GearTrainAnalyzer.Analyze` spreads speeds breadth-first over `GearAssembly.Relations`. It does not read `Belts` or `Chains`, although both carry a `GearRatio`.
- `GearMeshRelation.Result.PairData` (`CalculatedGearPairData`) already provides working pressure angle, contact ratios and working pitch diameters. `CalculatedGearData` provides tooth geometry.
- `AssemblySerializer` treats missing fields as defaults, so older files keep loading.
- `GearTrainPresenter.Refresh()` rebuilds the scene and report. Planetary sets use the separate `CreatePlanetaryReport()` route.
- `GearTrainForm` shows results in report tabs. `HtmlDocumentForm` displays a local HTML file.
- All projects target .NET Framework 4.8.1 with C# 10 and list source files explicitly in the `.csproj` files.

### Key Decisions
- **Rating standard: ISO 6336.** Chosen by you; it fits the metric, module-based models.
- **Structure: an `Analysis` module inside `Gears`.** Chosen by you; it reuses the models and adds no assembly to deploy with the add-on.
- **Every factor is kept in the result.** The grid, report and tests then use the same numbers, and an engineer can trace them.
- **Factors that need manufacturing data can be entered by the user.** The face load factor starts from a stated default and is marked as an assumption.
- **HTML report.** It reuses the existing window and needs no new package.
- **File version stays at 1.** All new fields are optional.

### Proposed Changes
1. **Power flow.** Treat meshes, belts and chains as one list of connections, each with a speed factor and efficiency. Spread speed outward from the input, then add up torque from the outputs back to the input. Input power is fixed; losses reduce the power that reaches the outputs.
2. **Materials.** Supply a small built-in set: through-hardened, case-hardened and nitrided steels, cast iron, and bronze or plastic for reference only. Each entry names the source of its strength values.
3. **ISO 6336 rating.**
   - Contact: `sigmaH = ZH ZE Zeps Zbeta sqrt(Ft / (d1 b) * (u + 1) / u) * sqrt(KA Kv KHbeta KHalpha)`.
   - Bending: `sigmaF = Ft / (b mn) * YF YS Yeps Ybeta * KA Kv KFbeta KFalpha`.
   - Permissible stresses use the material limits with life, size and relative surface factors. An idler uses a reduced bending limit because its teeth bend both ways.
   - `Kv` comes from accuracy grade and pitch line velocity.
4. **Presenter and UI.** Calculate ratings in `Refresh()` after the speed report. A rating problem becomes a warning and must not hide the scene. Add **Power flow** and **Strength** tabs, and edit the design case from the tree's root node.
5. **Report.** Build HTML from the result objects, encode all user text, and add Save and Print commands.
6. **Design assistant.** Search standard modules, tooth counts, helix angles and face widths. Reject candidates with undercut, low contact ratio or an unsuitable face width to diameter ratio, then rate the rest with the same calculator the train uses.

### Data Models / Contracts
```csharp
public sealed class DesignCase
{
    public double InputPowerKw { get; set; }
    public double InputSpeedRpm { get; set; } = 1000.0;
    public double ApplicationFactor { get; set; } = 1.25;
    public double RequiredLifeHours { get; set; } = 20000.0;
    public double FaceLoadFactor { get; set; } = 1.3;
    public double MinPittingSafety { get; set; } = 1.0;
    public double MinBendingSafety { get; set; } = 1.4;
}

public static class PowerFlowAnalyzer
{
    public static PowerFlowReport Analyze(GearAssembly assembly, DesignCase designCase, Shaft inputShaft = null);
}

public static class Iso6336Calculator
{
    public static GearPairRating Rate(GearPairRatingInput input);
}

public static class CalculationReportBuilder
{
    public static string BuildHtml(CalculationReportData data);
}

public static class GearPairDesigner
{
    // The result holds the ranked candidates and, when there are none, the limits that rejected them.
    public static GearPairSearchResult Search(GearPairRequirements requirements, CancellationToken cancellation);
}
```

- `GearAssembly.DesignCase` is null when no loads have been defined.
- `GearComponent` gains `MaterialId` and `AccuracyGrade`; `Shaft` gains `OutputShare`.
- `GearPairRating` holds a status (`Pass`, `Marginal`, `Fail` or `NotRated`), a reason, stresses, safety factors and an ordered list of factors with symbol, value and origin.
- `IGearTrainView` gains `ShowAnalysis(...)` and `ShowInputSpeed(double)`, so a loaded speed reaches the toolbar.

### File Structure
- **New** `Gears\Model\Analysis\`: design case, materials, power flow and rating results.
- **New** `Gears\Calculator\Analysis\`: the four calculators above and the material library.
- **New** `GearsUI\Gui\Views\GearPairDesignerDialog.cs`
- **New** `Writerside\topics\Strength-Rating.md` and `Writerside\topics\Design-Assistant.md`
- **Modified** `GearTrainAnalyzer.cs`, `GearAssembly.cs`, `GearComponent.cs`, `Shaft.cs`, `AssemblySerializer.cs`
- **Modified** `GearTrainPresenter.cs`, `NodePropertiesFactory.cs`, the gear and shaft node properties, `IGearTrainView.cs`, `GearTrainForm.cs`, `HtmlDocumentForm.cs`
- **Modified** `Gears.csproj`, `GearsUI.csproj` and `UnitTests.csproj` to list the new files

### Architecture Diagram
```mermaid
graph LR
  Form[GearTrainForm] --> Pres[GearTrainPresenter]
  Pres --> Flow[PowerFlowAnalyzer]
  Pres --> Rate[Iso6336Calculator]
  Pres --> Rep[CalculationReportBuilder]
  Pres --> Des[GearPairDesigner]
  Flow --> Asm[GearAssembly]
  Flow --> Rate
  Mat[MaterialLibrary] --> Rate
  Des --> Rate
  Rate --> Rep
```

### Risks
- **A plausible but wrong rating** is the main product risk. Check complete published worked examples, not only single factors, before calling the feature ready. An independent gear engineer should review it before sale.
- **Access to standards:** ISO 6336 is a paid document. Formulas and material values need a citable source; any value that cannot be sourced is left for the user to enter.
- **Changed behaviour:** once belts and chains carry speed, a train whose belt and gear paths disagree will be reported as locked. This is correct, but such files previously showed results.
- **Default factors may be unsuitable.** They are visible, editable and listed as assumptions in the report.

# Roadmap

### Later Releases
In suggested order, based on engineering value and what the code already supports:
1. **Shafts and bearings:** supports, reactions, bending and torsion, deflection and L10 life. Tooth forces from this release become the loads.
2. **Undo, autosave and unsaved-changes prompt:** snapshots can reuse `AssemblySerializer`.
3. **Internal and planetary ratings,** including planetary power flow and load sharing between planets.
4. **Belt and chain capacity,** using manufacturers' data.
5. **Bevel and worm ratings,** each under its own standard.
6. **Manufacturing data:** span and over-pin measurements, tolerances, DXF profiles and a gear data table for drawings.
7. **AGMA ratings** for the US market.

### Before Charging $100
These are product decisions rather than part of this build:
- Independent review of the ratings, with the validation examples published.
- A signed installer, a trial and a licensing method.
- A check that third-party components and Alibre libraries may be redistributed commercially.
- A trial with a few practising engineers, to test the price and the order of this roadmap.

### Effort for This Release
I would estimate roughly 30 to 60 minutes of my working time for the five delivery steps, including builds and test runs (the full test suite last took 78 seconds). Finding citable validation examples is the least certain part. Independent engineering review is additional and is not included.

# Testing

### Validation Approach
Build `Gears.sln` and run the full `UnitTests` suite after each step. Compare ratings with published worked examples and record the source and tolerance beside each test.

### Key Scenarios
- 10 kW at 1000 rpm gives 95.49 Nm on the input shaft; a 3:1 stage without losses gives 286.5 Nm on the output.
- A train that mixes gears, a belt and a chain gives a speed and torque for every shaft.
- At least one spur and one helical pair match complete published examples within the stated tolerance.
- Saving and loading keeps the design case, materials, grades and output shares.
- The report shows the same stresses and safety factors as the Strength tab.
- Every design assistant candidate still meets its targets when added to a train and rated there.

### Edge Cases
- No design case, zero power, zero speed or a missing material: no rating, with a clear reason.
- Closed power loops, disconnected shafts and unsupported pairs: "undetermined" or "Not rated".
- An idler gear uses the reduced bending limit.
- Files saved by the current version load with the same geometry.
- Names containing HTML characters appear as plain text in the report.
- An impossible design request returns no candidates and explains which limit was hit.
- A cancelled search leaves the current train unchanged.

### Test Changes
- Add `TestPowerFlow`, `TestMaterialLibrary`, `TestIso6336Calculator`, `TestCalculationReport` and `TestGearPairDesigner`.
- Extend the serializer and presenter tests, including test views that implement `IGearTrainView`.
- Existing geometry and export tests stay unchanged and must pass.

# Delivery Steps

### ✓ Step 1: Add the design case and power flow through gears, belts and chains
Every connected shaft shows speed, torque and power, and the load inputs are saved with the train.

- Add `DesignCase` to `GearAssembly` and `OutputShare` to `Shaft`.
- Extend `GearTrainAnalyzer` so speed passes through belts and chains.
- Add `PowerFlowAnalyzer` with connection efficiencies, output shares and closed-loop detection.
- Save and load the new optional fields in `AssemblySerializer`, including the input speed.
- Add the Power flow tab and edit the design case from the tree's root node.
- Add power flow, mixed-drive and old-file tests.

### ✓ Step 2: Add materials and gear accuracy grades
Each gear can be given a sourced or user-defined material and an ISO 1328 accuracy grade.

- Add the material model and `MaterialLibrary`, with a source for every strength value.
- Add `MaterialId` and `AccuracyGrade` to `GearComponent` and show them in the gear properties.
- Store custom materials in the saved train.
- Handle a missing or unknown material as "Not rated".
- Test the library, property editing and saving.

### ✓ Step 3: Rate spur and helical pairs based on ISO 6336
Supported pairs show contact and bending safety factors that agree with published examples.

- Add `Iso6336Calculator` for external spur, helical and herringbone pairs.
- Return every factor, with its origin, in `GearPairRating`.
- Reduce the bending limit for idlers and return "Not rated" for unsupported pairs.
- Calculate ratings in `GearTrainPresenter.Refresh()` and show them in the Strength tab.
- Verify complete spur and helical examples from cited sources.
- Document the method, limits and assumptions in `Strength-Rating.md`.

### ✓ Step 4: Produce the calculation report
An engineer can view, save and print a complete, traceable calculation record.

- Add `CalculationReportBuilder` and optional project details (project, author, revision).
- Include inputs, geometry, materials, factors, results, warnings, assumptions and program version.
- Add print support to `HtmlDocumentForm` and report commands to the File menu.
- Test that report values match the ratings and that user text is encoded.

### ✓ Step 5: Add the gear pair design assistant
The user can turn a target ratio, power and speed into ranked, rated gear pairs.

- Add `GearPairDesigner`, using standard modules and the same ISO 6336 calculator.
- Reject undercut, low contact ratio and unsuitable face widths.
- Rank candidates by centre distance or estimated mass.
- Add `GearPairDesignerDialog` with background search, cancel and an action that creates a new train.
- Test feasible, impossible and cancelled searches.
- Add `Design-Assistant.md` and update `Gears-Overview.md`.