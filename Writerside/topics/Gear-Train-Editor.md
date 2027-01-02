# Building a gear train in the editor

<link-summary>Use the parts palette to add, connect, and position parts in the 3D gear-train editor.</link-summary>

The gear-train editor keeps the part menus, property grid, calculations, and reports available while adding a palette beside the 3D view. Palette drops add parts to the current train; menu commands labelled **New train with…** start a replacement train.

## Add a part

Use the **Parts** palette in the 3D view tab. Expand a group to see its part icons. Timing-pulley families and roller-chain series have a selector that chooses the profile used for the next part. Hover over an icon for its description.

You can double-click an icon or focus it and press **Enter** to add it. A selected shaft receives the part; when no shaft is selected, the part is added on a floating shaft. The shaft icon creates an empty shaft and can only be used in empty space.

You can also drag an icon into the 3D view:

| Drop target | Result |
|---|---|
| Empty space | Adds a floating shaft and part at the cursor's projected position. |
| Shaft | Mounts the part beside the shaft's existing parts. |
| Gear, pulley, or sprocket | Opens a menu to mesh, belt, or chain with it, or mount on the same shaft. Choices that do not apply are disabled and show a reason. |
| Belt or chain | Refused; drives cannot be used as drop targets. |

When dragging, the target is highlighted, the status bar describes the available result, and the cursor indicates whether the drop is accepted. Wireframe display is temporarily made solid so targets can be picked, and animation pauses. Both settings return to their previous state when the drag ends or is cancelled with **Esc**.

A rack needs a compatible involute pinion and a worm wheel needs a worm, so neither can be placed alone or mounted on a shaft. Drops are not available while editing a planetary stage.

## Floating groups

A part added in empty space starts a floating group. Mates, belts, and chains can be added to floating parts before the group is connected to the main train. The tree marks floating shafts with **(floating)**. The first shaft in a floating group owns its position; edit **Origin X**, **Origin Y**, and **Origin Z** in the property grid to move the group. Other shafts in that group are positioned by their connections.

Floating groups are saved and loaded with the train. They do not turn with the input, and they do not change the overall ratio reported for the input-connected train.

## Connect a floating group

Select one part on the input-connected train and one part on a floating group, then choose **Edit | Connect selected**. The parts must be parallel involute gears, timing pulleys with the same profile, or sprockets from the same chain series. For a floating group with several shafts, select the part on its first shaft; if another shaft is selected, the editor names the shaft to use.

After connecting, the group's speeds follow the input and it becomes part of the overall train ratio. Parts can still be selected and edited through the tree, property grid, and 2D or 3D views.

## View controls

The toolbar above the 3D view provides **Fit**, **Parts**, **Wireframe**, **Shafts**, and **Animate**. The matching menu commands remain available, and their checked states stay synchronized with the toolbar.

## Workspace context menu

Right-click a part in either the 2D or 3D view to select it and open its context menu. Right-clicking an already-selected part keeps the current multi-selection; right-clicking empty space keeps the selection, which is useful in 3D wireframe mode. The menu can delete all selected gears, shafts, belts, and chains. Deleting a gear or shaft also removes the branches driven by it.

Gear context menus offer compatible mating parts, including meshed gears, racks, crossed helical gears, bevel and hypoid mates, cycloidal mates, and worm wheels where applicable. Timing pulleys offer a belted pulley, and sprockets offer a chained sprocket. Internal gears do not offer rack or crossed-helical mates, herringbone gears do not offer crossed-helical mates, and racks and worm wheels do not offer a mating-part action. Part edits are disabled while a planetary stage is open.
