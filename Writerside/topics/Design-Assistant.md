# Gear-pair design assistant

<link-summary>Searches and ranks rated external spur and helical pairs for a target ratio, power, speed and safety factors.</link-summary>

Open **File | Design gear pair** to search for candidate external spur and helical pairs. The assistant runs its search in the background. Selecting **Create new train** opens the candidate in a separate gear-train window; it does not replace or modify the train from which the assistant was opened.

## Search inputs

The dialog lets you set:

- Target ratio and ratio tolerance.
- Input power and speed.
- Minimum pitting and bending safety factors.
- A built-in rated material.
- Ranking by centre distance or estimated mass.

Only built-in materials with the required strength and elastic properties are offered. Custom materials saved in an existing train are not searched by the assistant.

## Search space

The search uses these standard options and limits:

- A fixed 20° pressure angle.
- Modules from 0.5 to 10 mm using the built-in standard-module list.
- Pinion tooth counts from 18 to 60 and wheel tooth counts up to 150.
- Helix angles of 0°, 15°, 20°, 25° or 30°; 0° produces a spur pair.
- Face widths of 6, 8, 10, 12 or 16 times the module, subject to a face-width-to-pinion-diameter ratio between 0.2 and 0.8.
- A minimum transverse contact ratio of 1.2 and a maximum of 50 displayed candidates.

Candidates are rejected when they miss the ratio tolerance, risk undercut, fail the contact-ratio or width checks, or miss either requested safety factor. If none remain, the dialog reports the limits that rejected the candidates. The search can be cancelled; a cancelled search does not alter the current train.

## Rating assumptions

Each candidate is rated with the same screening calculator used by the gear-train strength view. The search dialog does not expose every rating input; it uses these defaults:

- Application factor `KA` = 1.25 and required life = 20,000 hours.
- Face load factor `KH-beta` = 1.3, transverse contact load factor `KH-alpha` = 1.25 and transverse bending load factor `KF-alpha` = 1.35.
- Composite contact surface factor = 0.85.
- No dynamic-factor override; the calculator estimates `Kv` from speed and accuracy grade.

These values are starting assumptions, not universally suitable design values. After creating a train, inspect its design case and every factor, change inputs where necessary, and rerun the analysis; a candidate may no longer meet its targets after the assumptions change.

The ratings are **screening estimates based on ISO 6336**, not complete ISO calculations, certification or approval for manufacture. Review their scope and limitations in [Gear-pair strength ratings](Strength-Rating.md). Estimated mass assumes solid steel-equivalent blanks and is for relative ranking only; it is not a manufacturing mass estimate.
