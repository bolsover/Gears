# Gear-pair strength ratings

The strength tab provides a **screening estimate based on ISO 6336** for external parallel-axis involute spur, helical and herringbone pairs. It is not a complete ISO 6336 rating, certification, or approval for manufacture. A `Pass` means only that the estimate clears the safety targets in the saved design case; it is not evidence that the actual gear will pass a standards-compliant design review.

Use the displayed factor list to review every input and assumption. The rating reason and factor origins are part of the result and are included in the calculation report. An engineer must verify the assumptions, material data, manufacturing details, lubrication, load spectrum and final design independently.

## Supported scope

Rated pairs must be external, parallel-axis involute spur, helical or herringbone gears with solved mesh geometry, both gears mounted on shafts, a determinate power flow and usable material strength and elastic properties. Unsupported geometry, missing materials, indeterminate loads and negative profile shifts return `NotRated`; they are not reported as passing.

Internal gears, planetary sets, racks, crossed-axis, bevel, hypoid, worm and cycloidal gears are not rated. This screening model does not check shafts, bearings, rim strength, scuffing, micropitting, variable-load spectra or belt and chain capacity.

## Screening assumptions

The rating exposes its factors, units and origins so that the estimate can be reviewed and reproduced. Important limitations include:

- When no dynamic-factor override is entered, `Kv` uses a simple speed-and-accuracy-grade estimate. It is not an ISO 6336-1 dynamic method and does not model resonance, mesh stiffness or measured manufacturing deviations.
- `KA`, `KH-beta`, `KH-alpha`, `KF-alpha`, the composite contact surface factor and the optional dynamic-factor override are user inputs. Defaults are editable assumptions; shaft deflection, alignment, actual flank roughness and lubricant properties are not calculated.
- The screening `KF-beta` is derived from `KH-beta` using a simplified tooth-height exponent. It does not replace a complete load-distribution calculation.
- Contact geometry factors use the solved pair geometry, but the single-pair contact allowance and some material, size, surface and life factors are simplified or user supplied. They do not reproduce all ISO 6336-2 methods and material-specific curves.
- Tooth-root form and stress-correction values use a simplified zero-profile-shift baseline adjusted for virtual tooth count, with a 20-tooth-reference floor on `YF`. Positive profile-shift benefit is not credited; negative profile shifts are not rated. The actual generated root, hob tip radius, load point, thin-rim effect and root fillet are not solved. The root load-sharing factor is fixed to unity rather than calculating the standard's full contact-ratio-dependent correction.
- The helical tooth-root factor is an approximation. A published helical example is tested within a 10% screening tolerance, but that does not validate the complete ISO method. Herringbone overlap is represented using one helix half-width.
- Idler teeth use an explicit screening reduction for reversed bending. This is an assumption, not a separate idler-rating method.

A result can therefore be optimistic or pessimistic for a particular gear. Do not select or release a design solely from the status label.

## Verification

`UnitTests/TestIso6336Calculator.cs` includes published spur and helical examples as bounded screening benchmarks. The spur test checks the reported stress and safety values within explicit tolerances; the helical test compares contact stress, both member root stresses and safety factors within a 10% screening tolerance. These checks do not validate the complete ISO methods. Independent gear-engineering review and full validation against complete ISO 6336 worked examples are still required before commercial design use.

## Calculation report

Use **File | Save calculation report (HTML)…** to save a self-contained HTML snapshot, or **File | Print calculation report…** to open the Windows print dialog. Select a PDF printer there to create a PDF. Each report can include project, author and revision details; those values are collected for that report and are not saved back into the gear-train file.

The report includes the design-case inputs, gear and shaft geometry, materials and their strength sources, gear-train speeds and ratios, power flow, strength ratings and every reported factor with its origin, warnings, assumptions and program version. User-provided text is HTML-encoded. A design case is required to generate the report, and all strength values remain screening estimates rather than a complete ISO calculation or certification.

## References

- ISO 6336-1:2019, *Calculation of load capacity of spur and helical gears — Part 1: Basic principles, introduction and general influence factors*.
- ISO 6336-2:2019, *Calculation of load capacity of spur and helical gears — Part 2: Calculation of surface durability (pitting)*.
- ISO 6336-3:2019, *Calculation of load capacity of spur and helical gears — Part 3: Calculation of tooth bending strength*.
- MechanixCalc, [Gear contact and tooth-root bending stress to ISO 6336 explained](https://www.mechanixcalc.com/guides/gear-contact-bending-stress-iso-6336) — secondary reference and the source of the published spur example.
- MechanixCalc, [Cylindrical Gears Calculator](https://www.mechanixcalc.com/gears) — secondary reference and source of the helical example inputs and reported results.
