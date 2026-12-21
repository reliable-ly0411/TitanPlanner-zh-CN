# Settings shortcut group regression (#26, #190)

On Mono, a table docked with `DockStyle.Fill` inside an auto-sized group can
feed its previous height back into the next layout. This can clip option rows
or push the last shortcut below the scroll range. The shortcut table uses
`DockStyle.Top` so its rows determine its height. The other settings tables
that exhibited the same growth on Mono also dock to the top on that runtime.

Mono includes the vertical scrollbar in `ClientSize.Width`. When the bar is
visible, the settings panel subtracts `SystemInformation.VerticalScrollBarWidth`
before sizing its columns. Native Windows Forms already excludes that space.
The fixture checks that the full-width group fits the resulting viewport and
that no horizontal scrollbar remains after layout settles.

When mounting or resizing the page changes the shortcut group's width, the
panel suspends layout of the help table while docking and text wrapping update
the column widths. A `finally` block resumes layout synchronously so the table
can measure the rows with their final widths.

The fixture uses the production Backstage control, settings layout helpers
and shortcut group. It builds 38 synthetic shortcut entries from real
dictionary descriptions and assigns test keys and scopes. The application
discovers its own shortcuts at runtime. Only a full application check can
confirm the registered count, keys and order for a given build.

The fixture substitutes the requested DPI for the unsupported Mono 6.x
`Control.DeviceDpi` getter and uses synthetic neighboring settings. It checks
option row containment on first activation, 12 warm activations, resizing
and restoring the initial width, table bounds, group overlap, vertical
scrolling to the final row and keyboard focus on a neighboring control.

Requires Python 3, Mono (`mcs` and `mono`) and an isolated X display. Example:

```sh
xvfb-run -a -s '-screen 0 1790x1080x24 -dpi 120 -extension GLX' \
  python MissionPlannerTests/ShortcutLayout/run-isolated.py --dpi 120
```

Use matching display and `--dpi` values. Use `--language zh-Hans` or
`--language en-US` for the stock-language controls. To demonstrate the
regression, repeat using `--planner-source /path/to/the/prior/ConfigPlanner.cs`
from an earlier commit.

Use `--native-measurement` with the current source to select the Windows
table subclasses in the extracted fixture. This checks checkbox size changes
after text, font and visibility updates. It compares constrained shortcut
measurements with a plain table and repeats the resize and scroll checks.
The fixture still uses Mono's layout engine. Verify natural-size cache
invalidation and performance separately on Windows.

## Historical measurements for #26

These figures predate the #190 fixture changes. On Mono 6.8 at 120 DPI and root width 766 px the old source failed with group
height 880→1045 px on a same-width return (scroll height 2954→3119 px). With the
fix, the group remained at 1657 px and total scroll height 3731 px throughout
same-width returns and after restoring the original width. Enhanced Chinese
checks passed at 96/120/144/192 display DPI and stock Simplified Chinese and
English passed at 120. Windows DPI, full application performance and the previously
observed native pause require separate measurements.
