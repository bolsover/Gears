---
sessionId: session-270101-152032-1qy8
---

# Requirements

### Overview & Goals
Let users build a gear train by dragging part icons into the 3D view. A dropped part either attaches to an existing shaft or gear, or floats where it was dropped. All current menus and calculations stay available.

### Usability Review of the Current Layout
| Finding | Effect | Response |
|---|---|---|
| Parts are spread over seven type menus; pulley and sprocket profiles sit in submenus | Hard to discover, many clicks | Parts palette beside the 3D view |
| *Add* commands need the right part selected first | Errors such as "Select the gear that the new gear should mesh with" | The drop target replaces the prior selection |
| *Spur > Straight*, *Bevel > Spiral* and similar items replace the whole train without saying so in their caption | Work can be lost; the form has no undo | Palette drops always add. Menu captions say "New train with..." |
| No command adds an unconnected part | Sub-assemblies cannot be laid out first | Floating parts and groups |
| Animate and Fit view are only in menus | Frequent actions are slow to reach | Small toolbar above the 3D view |
| Nothing in the 3D view can be picked in wireframe mode | Drops could not find a target | Solid display while dragging |

### Scope
**In scope**
- A parts palette with icons, and drag and drop into the 3D view
- Attached, meshed and floating drops
- Floating groups, and joining a group to the train
- The small menu and toolbar improvements above

**Out of scope**
- Dropping into the 2D view
- Moving existing parts by dragging them in 3D. Floating positions are edited in the property grid.
- General undo/redo
- Planetary stages in the palette, because they replace the train and cannot be edited gear by gear
- Changes to gear geometry, rating or Alibre export

### User Stories
- As a designer, I want to drag a gear onto a shaft so that I don't have to select the shaft and search menus.
- As a designer, I want to drop a part in empty space so that I can lay out a sub-assembly before connecting it.
- As a new user, I want to see the available part types as icons so that I can discover what the program offers.

### Functional Requirements
**Palette**
- Groups: Shaft; Spur and Helical; Bevel (standard, Gleason, spiral, zerol, hypoid pinion); Worm; Cycloidal; Timing pulley; Sprocket; Mating parts (rack, worm wheel).
- Pulleys and sprockets show one icon per belt family or chain type. A profile selector in the group sets the size that will be dropped.
- Each icon has a caption and tooltip. The palette can be collapsed.
- Keyboard alternative: Enter or double-click adds the part to the selected shaft, or floating when no shaft is selected.

**Drop behaviour**

| Target | Result |
|---|---|
| Empty space | New floating shaft at the drop point, carrying the part |
| Shaft | Part is mounted beside the existing parts |
| Gear, pulley or sprocket | Popup: **Mesh / belt / chain with it**, **Mount on the same shaft**, **Cancel** |
| Belt or chain | Refused with a reason |

- Popup choices that do not apply are disabled and give the reason.
- A meshed part is placed on the side where it was dropped.
- A rack needs an involute pinion and a worm wheel needs a worm. They cannot float or be mounted alone.
- A shaft icon can only be dropped in empty space.
- In an empty train, the first dropped part becomes the input.
- While dragging, the target is highlighted, the cursor shows whether the drop is allowed, and the status bar describes the result.
- Esc cancels without changing the train. The new part is selected after a drop.
- Drops are refused, with an explanation, while a planetary stage is open.

**Floating groups**
- Mates can be added to floating parts. Groups are labelled "(floating)" in the tree, and their position can be edited.
- Floating parts are saved and loaded with the train.
- **Connect selected** joins a floating group to the train for parallel involute gears, belts and chains. The part joined must be on the group's own first shaft; otherwise a message names the right shaft.
- Floating parts do not turn with the input. The overall ratio still refers to the connected train.

### Non-Functional Requirements
- Existing trains load and solve with identical results.
- Hovering must not rebuild the scene.
- Works both stand-alone and when hosted in Alibre Design, on .NET Framework 4.8.1.

# Technical Design

### Current Implementation
- `GearTrainForm` builds its layout in code: tree and property grid on the left, *3D view* / *2D view* tabs above report tabs on the right (`CreateRightSplit`).
- `HelixAssemblyViewport` is a WPF control in an `ElementHost`. It maps hit models to parts through `_modelTags`, which is filled only in solid mode.
- `GearTrainPresenter` has add commands that take a target. `AddMate` also accepts `centreLineAngleDeg`.
- `AssemblySerializer` already stores the origin and axes of each shaft.

### Key Decisions
1. **Separate `PartDropController`** (your choice). It holds the drop rules without UI types, so they can be unit tested.
2. **Popup for every drop on a gear, pulley or sprocket** (your choice).
3. **Reuse existing commands for attached and meshed drops**, so these follow today's tested paths.
4. **Carry a string part key in the drag data.** This avoids passing .NET objects between the WinForms palette and the WPF viewport.
5. **Leave `IGearTrainView` unchanged**, because more than a dozen test views implement it.

### Changes to Existing Logic and Why
| Change | Why it is beneficial | Protection |
|---|---|---|
| `GearAssembly.Solve()` starts again from an unconnected group when it can make no more progress | Without it, a mate added to a floating part throws "Cannot place the driven gear" | The first shaft is still solved first. The new path runs only where today's code throws |
| `Refresh()` passes the last *connected* shaft to `GearTrainAnalyzer.Analyze` as output | The analyzer defaults to the last shaft, so a floating part would blank the overall ratio | Analyzer unchanged. `TestAnalyzer_UnconnectedShaftIsReportedWithAWarning` must still pass |
| The part creation inside `NewTrain` moves to a shared factory method | Menus and palette use the same defaults | Extraction only; names, defaults and counters stay the same |
| "New train" captions in the menus | Makes the destructive action clear | Text only |

### Proposed Changes
**Layout.** Put the palette in a collapsible panel left of the 3D view, inside the *3D view* tab, so icons are close to the target. Put a toolbar above it with Fit, Wireframe, Shafts and Animate, kept in step with the existing menu items.

**Viewport.** Set `AllowDrop` and raise drag events carrying the part key, hit part and drop ray. Highlight by swapping the material of the hit model and restoring it on leave or drop. If wireframe is on, the form shows the scene solid during the drag and restores it afterwards. Animation pauses during the drag.

**Drop position.** For empty space, intersect the drop ray with the world XY plane, because the default shaft axis is Z. If the view is almost edge-on to that plane, use a camera-facing plane through the scene centre. For a mesh, intersect the ray with the plane through the target gear, normal to its shaft. The angle in the shaft's X/Y frame becomes `centreLineAngleDeg`.

**Mounting.** Use `AddGearToShaft`, `AddPulleyToShaft`, `AddSprocketToShaft` and `AddCycloidalGearToShaft` where they fit. A new general method covers helical, bevel, hypoid and worm parts and uses the same 2 mm axial gap. The dropped icon decides the gear type; an involute part takes its module and pressure angle from the last involute gear on the shaft.

**Solver restart.** Seed only a group that contains no placed shaft. Prefer a shaft that is not driven by any pending relation, belt or chain. If no valid seed exists, for example in a closed loop, throw today's error.

**Failure handling.** New presenter methods solve before they finish and remove what they added if solving fails.

### Data Models / Contracts
```csharp
public enum DropAction { None, Float, MountOnShaft, Mesh, Belt, Chain }

public sealed class PartSpec
{
    public string Key { get; }          // e.g. "gear.helical", "pulley.<profile>"
    public string Group { get; }
    public string Caption { get; }
}

public sealed class PartDropController
{
    public IReadOnlyList<DropOption> GetOptions(PartSpec part, object target);
    public void Execute(PartSpec part, object target, DropAction action, DropLocation location);
}

// GearTrainPresenter additions
public GearComponent CreatePart(PartSpec part);
public Shaft AddFloatingPart(PartSpec part, Placement3D placement);
public GearComponent AddPartToShaft(PartSpec part, Shaft shaft);
public void ConnectParts(GearComponent driver, GearComponent driven);
```
`DropOption` holds the action, whether it is enabled, and the reason if it is not. `DropLocation` holds the floating origin and the optional centre-line angle.

### File Structure
- **New** `GearsUI\Gui\DragDrop\`: `PartSpec.cs`, `PartCatalogue.cs`, `DropOption.cs`, `DropLocation.cs`, `PartDropController.cs`
- **New** `GearsUI\Gui\PartPaletteControl.cs` and `GearsUI\Gui\PartIconFactory.cs`. Icons are drawn in code so they scale with display DPI.
- **New** tests in `UnitTests\`: `TestPartDropController.cs`, `TestFloatingGroups.cs`
- **Modified** `GearTrainForm.cs`, `HelixAssemblyViewport.cs`, `GearTrainPresenter.cs`, `ShaftNodeProperties.cs`, `GearAssembly.cs`
- **Modified** `GearsUI.csproj` and `UnitTests.csproj`, which list source files explicitly
- **Modified** a Writerside topic for the new workflow

### Architecture Diagram
```mermaid
graph LR
  PP[PartPaletteControl] -->|part key| VP[HelixAssemblyViewport]
  VP -->|target and ray| FM[GearTrainForm]
  FM -->|options and popup choice| DC[PartDropController]
  CAT[PartCatalogue] --> PP
  CAT --> DC
  DC --> PR[GearTrainPresenter]
  PR --> GA[GearAssembly.Solve]
  PR -->|Refresh| FM
```

### Risks
- **Drag and drop inside Alibre** relies on the host's UI thread mode. If registration fails, keep the editor usable and rely on Enter or double-click.
- **Ambiguous depth in 3D:** a 2D cursor cannot define depth. The fixed drop plane and editable position make the result predictable.
- **Overlapping floating parts:** positions are not checked for collisions. The user can edit the position.
- **Empty shafts:** scene building, saving and Alibre export of a shaft without parts need explicit checks.

# Testing

### Validation Approach
Build `Gears.sln` and run all unit tests. Rules, placement and solving are tested without a UI. Form and viewport tests cover construction and event wiring.

### Key Scenarios
- Each catalogue part floats at the requested position, except parts that need a mate.
- Each mountable part lands on a shaft without axial overlap.
- A mesh dropped above its driver gets a centre-line angle of about 90 degrees.
- A mate, belt and chain can each be added to a floating part.
- A floating group survives saving and loading.
- **Connect selected** joins a group, and its speeds then follow the input.
- The overall ratio stays the same after a floating part is added.

### Edge Cases
- Incompatible targets return disabled options with a reason.
- A failed or cancelled drop leaves shafts, relations and selection unchanged.
- Joining through a shaft other than the group's first is refused.
- Closed loops without a valid start still give today's error.
- Drops on an empty train, an empty shaft and an open planetary stage behave as specified.
- Wireframe and animation return to their previous state after a drop or cancel.

### Test Changes
- Add `TestPartDropController.cs` and `TestFloatingGroups.cs`.
- Extend `TestHelixMeshAdapter.cs` for viewport highlighting.
- Keep existing solver and presenter tests unchanged as the regression check.

### Manual Check
The real mouse drag, both stand-alone and inside Alibre Design, needs a short check by you because unit tests cannot cover it.

# Delivery Steps

### ✓ Step 1: Support floating parts and groups in the model and presenter
Floating parts and connected floating groups solve, save and report correctly, while existing trains give the same results.

- Extend `GearAssembly.Solve()` to restart from an unconnected group only where it throws today.
- Extract the part creation in `NewTrain` into a shared factory without changing its defaults.
- Add `PartSpec` and `PartCatalogue`, then `CreatePart`, `AddFloatingPart` and `AddPartToShaft` with rollback on failure.
- Pass the last connected shaft as output in `GearTrainPresenter.Refresh()`.
- Add `TestFloatingGroups.cs`, including save/load, empty shafts and closed loops.

### ✓ Step 2: Implement the drop rules in PartDropController
Every combination of part and target gives a defined, unit-tested set of actions.

- Add `DropOption`, `DropLocation` and `PartDropController`.
- Return disabled options with reasons for incompatible targets and planetary stages.
- Route actions to the existing mount, mesh, belt and chain commands, or to the new presenter methods.
- Calculate the centre-line angle and floating position from the drop ray.
- Add `TestPartDropController.cs`.

### ✓ Step 3: Add the parts palette and improve the form layout
Users can see all part types beside the 3D view and add them by keyboard or double-click.

- Create `PartPaletteControl` with groups, tooltips and profile selectors, and `PartIconFactory` for scalable icons.
- Place the collapsible palette in the *3D view* tab of `GearTrainForm`.
- Add the toolbar for Fit, Wireframe, Shafts and Animate, kept in step with the menus.
- Change the captions of menu items that replace the train to say "New train with...".
- Add form and palette construction tests.

### ✓ Step 4: Enable drag and drop into the 3D view
Dragging an icon into the 3D view adds a floating, mounted or meshed part with clear feedback.

- Add drag events, hit testing and target highlighting to `HelixAssemblyViewport`.
- Connect the viewport to `PartDropController` in `GearTrainForm`.
- Show the popup for drops on gears, pulleys and sprockets, with unavailable choices disabled.
- Show the expected result in the status bar and support Esc to cancel.
- Pause animation and show solid parts while dragging, then restore both.
- Test highlighting, cancelling and restoring the view state.

### ✓ Step 5: Add floating group editing and joining
Users can position floating groups, join them to the main train and read how to do so.

- Label floating shafts in the tree and add position properties in `ShaftNodeProperties`.
- Implement `ConnectParts` with compatibility checks and rollback.
- Add the **Connect selected** command for parallel gears, belts and chains.
- Test joining, refusal through the wrong shaft, and speeds after joining.
- Update the Writerside documentation for the palette, floating parts and joining.