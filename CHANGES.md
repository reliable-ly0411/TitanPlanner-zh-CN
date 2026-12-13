## Desktop display and offline browsing

- Parameter details link to offline references with the same key. Additional Lua and PX4 descriptions are searchable in Chinese.
- ArduPilot log replay can annotate earlier startup messages once the firmware is identified. Chinese speech now covers more recorded Copter and Plane warnings.

- Offline Chinese references are searchable from the parameter description header and the message list. Live annotations require a matching source. Chinese speech uses dedicated spoken wording while preserving existing alert triggers and custom phrases.

- Simulation venues show the most recent year first while retaining the selected location. Dev, Beta and Stable downloads use separate caches; explicit local packages remain available.
- Long bilingual HUD messages wrap within their display area. Windows QuickView titles support saved Chinese names in the English interface, and tool windows provide readable descriptions and hover text.
- Map propagation overlays follow the current settings. Bundled TitanPlanner artwork uses the upstream visible proportions and stays beside the connection controls when space permits.
- The bundled MakeFlyEasy toolbar mark keeps its white caption legible on light themes.
- Parameter table searches update row visibility in one batch while retaining the full parameter set, sorting and source-matched descriptions.
- Parameter descriptions load in the background for the identified firmware, use a compact runtime Chinese catalog and require less temporary memory when preparing official descriptions. Reviewed Chinese notes and offline message annotations keep their original identifiers, values and source matching.
- Saved startup images preview in the background when opening settings or selecting them again.
- The selected theme shows its full display name and filename on hover in ground station settings.
- DataFlash field lookups use distinct message and field keys, with instance columns scoped to each log.

Flight Data Status groups fill top to bottom and continue to the right, with native horizontal scrolling as in upstream.

Flight Data Status keeps neighboring columns close and steady for ordinary values while preserving full hover names and values.

Flight Data Status packs groups using the widest rendered name/value pair, with a smaller gutter.

Flight Data Status now fits adjacent name/value pairs into multiple groups when the viewport is wide enough.

On Windows, the Actions tab uses its own scrollbar even when the compact Flight Data viewport is shorter than its content.

The Windows Flight Data Video, Actions, Tuning and Preflight tabs support single-finger scrolling from empty content backgrounds when their content overflows.

## Optional hardware navigation

- The Initial Setup sidebar supports Tab, Shift+Tab, Enter, and Space in Optional Hardware. It scrolls the selected item into view when returning to Initial Setup.

## Field selection layout
Field picker group headings and numeric values now use readable text colors on both light and dark themes.

The field-selection dialog keeps compact name/value columns fully inside the available width, scrolls extra fields vertically, and provides full-text tips for abbreviated labels. Selection callbacks retain the original field keys.

Enhanced Chinese field selection describes the three gimbal angles in degrees while keeping their original field keys.

The HUD and tuning field pickers share the reviewed telemetry descriptions used by the QuickView editor in enhanced Chinese. Enhanced Chinese also localizes their search prompt and the tuning chart switch and tooltip. The tuning chart persists checks and removals. Column widths are measured from the original field keys in all languages.

Enhanced Simplified Chinese localizes the API sharing prompts and the CAN and BIN log file pickers opened from the Flight Data map menu.

## SD card formatting confirmation

Formatting the flight controller SD card requires explicit confirmation, with Cancel selected by default.

## Enhanced Chinese speech

Reviewed live PX4 events use the existing speech alert settings and retain the original text in the message list.

The first intervals for periodic custom speech and low-speed alerts use the same clock as later announcements.

Windows ground station settings offer installed Microsoft Chinese voices, automatic fallback, and a preview that yields to alerts. Enhanced Chinese speech uses localized mode vocabulary and telemetry templates, with source-matched firmware announcements, including PX4 1.17.0 quadrotor GNSS quality, sensor diagnostics and EKF2 preflight alerts, and the original MAVLink message retained in the log.

## PX4 events

Flight Data Messages shows live and recorded PX4 events with verified firmware metadata and reviewed Simplified Chinese annotations. Live connections can recover missing events, and cached firmware metadata is available for offline TLog playback.

## Enhanced Chinese display

Spectrogram panels are labeled X, Y and Z in enhanced Simplified Chinese.

The RTK saved positions use Chinese action buttons, and the two battery monitor groups show Chinese titles with their channel numbers.

FFT Setup shows Chinese sample-count guidance when the firmware metadata matches the reviewed wording.

On Windows, the Copter fence type selector shows the cached integer when it has no matching option. The readback below distinguishes missing options from unmatched values and explains source-matched bits on hover.

The HUD and toolbar show the current flight mode in Chinese above a smaller original English line in enhanced Simplified Chinese. The HUD shows 模式未知 above Unknown before a flight mode is available. Long labels fit their reserved area; unrecognized mode names retain their source text. Turtle is labelled 翻正自救, separately from Flip; Plane Autoland is labelled 自动着陆 and Rover Dock is labelled 自动停靠.

New Simplified Chinese profiles default to Bing Satellite. Saved map selections and provider coordinate projections are preserved.

In enhanced Simplified Chinese, the flight-data map’s altitude scale fits to the left of the visible zoom slider and keeps both endpoint values visible in compact windows.

Mission altitude references, bundled plugin menu entries and dashboard descriptions use localized display text while retaining protocol values and field keys. Dashboard field selection shows the original identifier beside its description. Vibration axes and mission altitude headers use context-specific labels. The map icon description dialog has Enhanced Simplified Chinese captions and shares its input history across languages.
Enhanced Chinese telemetry field labels distinguish the vehicle-reported communication drop rate from local reception quality and show its original c% unit.

Enhanced Chinese annotates the EKF3 IMU1 origin notice on the matching ArduPlane 4.6.3 build and GNSS fusion, spoofing and EKF2 preflight and sensor diagnostics on the matching PX4 1.17.0 quadrotor build in the Messages tab. Each row keeps the original message.

Ground Station Settings shows bilingual OSD color names in enhanced Simplified Chinese. Narrow selection fields show the Chinese name, and the list shows both names.

The enhanced Simplified Chinese preflight checklist editor uses shared telemetry descriptions, including time, mode, status, location and firmware fields, and bilingual color names. The saved fields, comparison codes and color values retain their original names. Narrow editor windows provide short color headings with full hover text.

## Parameter and planning tables

Waypoint table headers fit wrapped labels at the current display scale.

## Desktop appearance preferences

The settings provide separate dropdowns for window icons and startup images, each beside a single local-file picker and with its own preview, independent default resets, and persistent per-user imports. Window icons update during the session; startup images appear on the next launch. The startup footer identifies the modifier as lyy0405 and retains Michael Oborne and the TitanPlanner upstream credit. The current Windows installer’s Start menu shortcut follows the selected window icon. Built-in presets provide Mission Planner, TitanPlanner, and MakeFlyEasy artwork. Saved local artwork remains selectable.

## Bilingual parameter descriptions

Enhanced Chinese adds source-matched Chinese explanations after official English across pinned Copter, Plane/QuadPlane, Rover, Sub and Tracker releases. Copter and Plane/QuadPlane 4.7.2 and 4.7.3 include Chinese descriptions for all four OSD screen groups, along with reviewed telemetry and diagnostic descriptions. Copter and Plane/QuadPlane 4.7.2 and 4.7.3 show bilingual help for notification LED brightness and serial LED count. Copter, Plane/QuadPlane, Rover, Sub and Tracker 4.7.2 include reviewed serial protocol and baud-rate descriptions for ports 0–6. Rover and Tracker 4.7.2 include reviewed descriptions for log backend settings and read-only barometer diagnostics. Rover 4.7.2 and Tracker 4.7.1–4.7.2 show reviewed read-only inertial sensor IDs. Tracker 4.7.1 includes reviewed MAVLink message-rate and option descriptions across its 32 channels. Selected Rover and Tracker releases include bilingual link identifiers and global option descriptions. Rover and Tracker 4.7 releases add source-matched help for battery monitoring, power telemetry, servo output, inertial sensors, attitude reference, EKF3 input sources, compasses, GPS receivers, CAN bus and backend configuration, and RC input and signal-quality settings. Untranslated choices retain their original codes and labels. The parameter table searches both languages and supports full-text expansion. Missing or changed translations retain English and identify pending review; parameter values and write behavior stay unchanged.

## TitanPlanner-zh-CN upstream synchronization (2026-10-19)

Merged Titan-Dynamics/TitanPlanner master through `08602f654562`, preserving both Chinese variants, the fork's dependency fixes, Windows validation, and Chinese ZIP/MSI packaging. Ported enhanced Chinese display strings to the replacement 3D map settings and reconciled the new offline-map and directory-deletion flows. The inherited 32-bit MAVLink and terrain tests run with the fork's offline Windows regression suite. The Linux build retains both GMap drawing targets to separate shim-based library types from desktop GDI+, and uses the fork's patched Skia native version. Re-encoded all seven application icon frames losslessly as uncompressed DIBs with transparency masks so Mono can load the same Titan artwork. The splash screen references that shared icon instead of retaining a duplicate PNG-compressed copy. The Linux runtime smoke test now exercises the Titan themed action tabs and setpoint controls under enhanced Chinese with an explicitly selected map in its isolated profile. Dashboard defaults, saved arrangements and reset operations use explicit grid cells so Mono does not read uncomputed layout positions while layout is suspended. The runtime test verifies all 15 default cells plus save/reload/reset behavior. Property-grid theme colors now detect the optional category-splitter API at runtime, retaining Windows styling while allowing Mono startup.

## Reproducible release candidates

Windows and Linux validate the same pinned release-source identity. Candidate retries preserve the original source manifest while using the run's fixed validation policy. Automatic publication remains separately gated.

# Mission Planner - Titan Dynamics Edition - Features

What this fork adds on top of upstream [ArduPilot/MissionPlanner](https://github.com/ArduPilot/MissionPlanner), by area. It describes how the fork behaves today, not the history of how it got there; for that, use the git log. (`ChangeLog.txt` is upstream's own log.)

---

# Simulation layout

The simulation screen keeps location and heading controls reachable in smaller windows, wraps advanced options and vehicle choices, and scrolls when the available height is limited.

The Copter x simulation preset uses its own catalog defaults. If a required defaults file is unavailable or empty, startup reports the file and stops.

Enhanced Simplified Chinese Simulation offers sourced offline presets for national and regional CADC/CUADC venues and sports grounds at nine aviation institutions. The preset catalogue documents the public sources and how each simulation position and heading were derived.

# Branding & Theming

## Localized brand links

The PX4 toolbar preset includes QGroundControl's original PX4 artwork for both toolbar tones, with user-imported images taking priority.

The top-right transparent logo preserves the supplied artwork and offers independent ArduPilot and GitHub links with keyboard access. Keyboard focus is indicated below the active half, keeping the artwork continuous during interaction. It stays visible as pages, menu visibility and window sizes change. Dark toolbar backgrounds use a thin neutral contour around the original black ink, with proportional gaps beside the connection button and window edge. Narrow windows keep the logo together in the menu overflow and retain the connection controls on the toolbar.

## Tuning localization

The enhanced Simplified Chinese basic and extended tuning screens localize the slider help, current and historical Copter TUNE choices, and parameter rename warnings.
Extended tuning explains the filters beside their respective inputs in enhanced Simplified Chinese. RC6 through RC10 show the full selected option on hover and size their lists to the available width and height in every language.
Basic tuning rows keep native sliders fully visible at higher display scaling, and bilingual OSD color lists stay inside the screen near its horizontal edges.

## Titan Dynamics System Theme
The localized edition defaults to Mission Planner’s green `BurntKermit` theme for new installs. The bundled Titan Dynamics theme remains selectable; existing theme preferences are preserved. Theming also covers controls upstream leaves unthemed — `ListBox`, `PropertyGrid`, `MessagesList`, status tab, menu-bar icons, the Splash form, and toast notifications.

## Dark Windows Title Bars
Native Windows title bars now follow the application theme rather than always being light.

## New Application Icon, Splash, and Tab Icons
A new app icon (Titan Dynamics branding), redesigned splash screen, and a fresh icon set for the main top-level tabs in both dark and light variants. Window icons are cached on Windows and Mono, with native handle cleanup confined to Windows.

## Plane & Copter Default Icons
Tornado and Proton aircraft are the default rendered icons for plane and copter vehicle classes. Users can also drop in a custom aircraft icon image to override per-vehicle defaults entirely.

---

# HUD Overhaul

On Windows, double-click the flight-data HUD to open a separate window. Drag a side to resize with black bars as needed, or drag the bottom-right corner to keep the current HUD aspect ratio.

Ground Station Settings offers the legacy GDI+ switch for the flight-data HUD under Map & Display. The renderer choice takes effect after a restart.

## Layout & Typography
Major reflow of the HUD. Larger, optimized fonts; centering uses cached per-character metrics for stability; left/right scroller arrows scale with font size; mode display has a redrawn trapezoid background; heading scroller shows an `H` indicator for home heading; a degree symbol (`°`) instead of the literal `deg`; `Yaw` is labelled `Heading`.

## New Telemetry Readouts
- **AOA / SSA / critical AOA gauge** for fixed-wing
- **Low airspeed warning** (red) and **rate-of-change of airspeed** (blue bar)
- **Low ground speed warning**
- **Waypoint and wind arrows** on the HUD under the speed tape: the waypoint / home distance with an arrow pointing at it, and the wind speed with an arrow the way it blows, both relative to the nose. HUD Items (right-click the HUD) can hide either line
- **Dual GPS** support on the top bar
- **EKF / VIBE / GPS1 / GPS2** indicators repositioned to the right-most edge
- **ESC telemetry** in tlog graphs
- **Dual battery** display in the bottom-left

## Plugin-Overridable Icon Slots
Plugins can override the HUD's icon slots for custom telemetry and iconography.

## Pre-Arm & Flight Mode Rendering
Cleaner, more reliable display of pre-arm status and the active flight mode on the HUD.

## Leaner HUD
No Russian-localized HUD variant and no time readout; the CPU message and link stats sit out of the way of the flight instruments.

---

# 3D Map (Map3D)

## Real-Time Vehicle Rendering
The connected vehicle renders in 3D with default STL models per MAV type (plane, quadplane, copter, rover, boat, sub, tricopter, etc.) in correct colours, over terrain drawn out to just past the horizon (30–150 km depending on altitude). The model is uploaded to the GPU once and lit in a shader.

With several vehicles connected, every one is drawn with its own model, the ones not selected at half opacity as on the 2D map, each with a locating beacon (rings that grow out to the size of the waypoint markers and fade) and its system ID just above it, so they stand out from far off; selecting another puts the camera straight behind it, with its trail already recorded.

## Terrain Streaming Engine
Terrain streams Google Earth style:
- **Screen-space level of detail.** A tile quadtree is refined until each imagery texel is about a pixel on screen, up to zoom 24 within 100 m of the ground, 22 up to 500 m and 20 above, so detail follows what the camera actually sees; there is no zoom setting to manage.
- **Coarse first, centre outwards.** Load requests are ranked by distance relative to tile size and by angle from the view centre, re-ranked every frame, and dropped when no longer wanted. Tiles out of view are prefetched coarser so turning never shows holes.
- **No holes or overlaps.** A tile is replaced by its children only once all of them are loaded; skirts hide cracks between levels.
- **Off the UI thread.** Eight workers fetch imagery, sample elevation once per tile and build meshes; the render thread only uploads finished tiles within a per-frame time budget, with BGRA uploads, mipmaps and anisotropic filtering. A bounded GPU cache keeps recently seen terrain.
- **Shared imagery cache.** Imagery goes through the 2D map's tile cache, so tiles seen on the 2D map and imported `.mappack` files load instantly and offline mode works.
- **Elevation that always arrives.** Missing SRTM cells are downloaded instead of leaving gaps; tiles start from their parent's heights and are re-meshed when the data lands.
- **No reloads while flying.** Tiles keep their own UTM origins, so moving the scene origin never discards loaded terrain.
- **Light when hidden, quick to show.** Hiding the 3D map frees its terrain and elevation data so RAM drops back, while the view itself stays ready, so showing it again is near-instant. Elevation lookups never block the UI, and the vehicle model loads in the background.
- **Idle rendering.** Full frame rate only while something changes (connected vehicle, terrain streaming, markers, ADS-B, input, the 2D map moving, or the stats panel open); otherwise one frame a second.
- **Stats For Nerds** (3D map Settings, off by default): a colour-coded panel with FPS and a frame-time graph, terrain streaming internals (tiles, per-zoom histogram, GPU memory, queue, load rate, failures, elevation status), the camera view and GPU info.

## Camera & Visual Effects
- **FPV mode** with smooth camera movement and pitch-matched heading lines; Alt-F swaps between FPV and the chase view
- **HUD Overlay** setting: the DATA tab's HUD, with its items and plugin drawings, over the 3D view without its sky and ground
- **Clouds**: three drifting layers (cumulus, patchy mid-level cloud and high streaks) at least a kilometre above the vehicle, with cloudy and clear stretches, shaded from below, hidden behind high terrain and fading into the horizon; a **Cloud Density** setting from 0 (none) to 100, default 50, sets how much of the sky they cover
- **Orbital camera** mode
- **Distance haze** that fades terrain into the sky's horizon colour before the edge of the loaded terrain, at every altitude
- **Sky gradient** that follows the true horizon through pitch and roll
- **Heading indicators** and dynamic render distance
- **Trailing flight path** with Kalman-smoothed lines on all axes, curving into the vehicle along its velocity; render gated on stable telemetry
- **Smooth Movement** setting (on by default): the vehicle's position, altitude and attitude, its trail and ADS-B traffic are carried along between telemetry updates and filtered; off, everything is drawn from the raw telemetry. Disarmed, or when the position jumps more than 100 m, the vehicle and the view go straight to it instead of gliding across the map
- **High-altitude rendering** improvements

## ADS-B in 3D
ADS-B traffic is rendered with proper depth testing and pass ordering so it correctly occludes against terrain and the vehicle.

## Persistence & UX
- Camera distance, height, and angle saved on close
- Settings dialog overhaul with persistence and out-of-range guards, opened from a translucent gear icon in the top-left corner
- Configurable **Marker Size**, for the waypoints and the other vehicles' beacons
- Waypoint markers fade out as the vehicle comes within 61 m of them, gone at 15 m, rather than vanishing at once
- A yellow dot marks the centre of each numbered waypoint marker
- Reset button defaults aligned with settings defaults
- 2D ↔ 3D map waypoint and position synchronization
- Required-valid-GPS gate before vehicle tracking begins
- 3D Map cleanly stops on disconnect and tears down before app close

## GPU Acceleration
GPU acceleration is enabled application-wide, with a registry-level Windows GPU-preference hint to prefer the discrete GPU on hybrid systems.

---

# Tab & Layout Restructuring

## New Themed Tab Strip
Replaced the dated FlightData tab bar with a modern themed strip and refreshed icons.

## New / Re-purposed Tabs
- **Params tab** in FlightData and a Params panel co-located on the map
- **Tuning tab** in FlightData (vehicle-aware: plane/copter/rover)
- **Video tab** in place of the HUD's right-click Video menu: one source at a time (capture device, RTSP stream, MJPEG stream or GStreamer pipeline) with one Start/Stop button and a status indicator across the top (stopped, connecting, playing and its size, no video), remembered between launches, an RTSP URL that plays as entered with a HereLink preset, and boxes for the HUD overlay (Alt-H flips it) and OSD color, and for recording the HUD (with an Open Folder button)
- **Inspector tab** (MAVLink Inspector exposed without `Ctrl+F`), in the theme's colours with field values in the accent colour
- **Logs tab** unifying former Dataflash and Telemetry tabs
- Working **Status tab** in FlightData
- **Help tab** hidden by default; Gauges tab hidden by default

## Splits, Sizing & Defaults
Split percentages on every divider in the main GUI persist across launches, with faster swap and resize behavior. New installs default to maximized window and ~50% HUD width. HUD vertically centers when swapped with the map.

On compact Windows flight-data windows, the attached left HUD scales down without changing its aspect ratio or the saved map-divider position, leaving space for the Actions, Messages and Status tabs.

---

# Parameters

## Async Loading
Parameter documentation and ranges (~6000 entries) load asynchronously, eliminating the multi-second freeze on the Full Parameter List screen.

## Search & Autocomplete
Themed search bar with suggest-only autocomplete; search resets when navigating away. No warning dialog or obsolete presets on the param page.

## Other
- No confirmation dialogs after param writes (reboot-required and save-failed are still shown)
- Toast notification on successful param write
- Tree collapsed by default in tab embeddings to save space, with a drawn arrow on its show/hide button
- Param lists that are showing, including the one docked under the DATA map, reload once the full list has arrived after connecting
- **Reset** (to defaults) sits apart at the toolbar's right edge as a plain button
- User params can be set on the Flight Modes page

---

# Setup & Configuration Pages

## Betaflight-Style Motor Setup
**Motor Setup** (upstream's "Motor Test") is a Betaflight-style page in the Mandatory Hardware section, shown only for copter/quadplane vehicles, with live frame and class type images. The frame diagrams ship with the app, so they show on air-gapped setups, and are refreshed from ardupilot.org when online.

## Servo Output Tab
A revamped Servo Output panel with click-or-drag sliders for trim, an "Equidistant" min/max helper, and proper min/max-from-trim handling. The trim slider stays in sync with the combobox. Min, trim and max accept 500–2500 µs and step by 10. Edits are written in the background once you pause, so the page never waits on the vehicle.
Windows touch can scroll the Servo Output table from its empty background in either direction when the corresponding scrollbar is visible. The function list sizes to its option text. Simplified Chinese 2 also shows reviewed bilingual function names from Sub and AntennaTracker metadata.

## Radio & Calibration
Visual-stick-controls Radio Calibration UI with upstream's reversing logic; polished accel calibration.

## Other Setup Pages
Enhanced Simplified Chinese labels verified ESC protocols, flight modes and failsafe actions in Initial Setup, with dropdowns sized for the displayed options. The ESC calibration page wraps instructions above the button and keeps output settings accessible in compact windows.

The six-position accelerometer wizard displays verified orientation prompts and results in Enhanced Simplified Chinese.

GUI cleanups across Accelerometer Calibration, Compass, Failsafe, Flight Modes, Initial Setup Serial; Battery Monitor pages merged into one unified screen; voltage/current calibration enabled regardless of selected sensor. Flight Modes shows its modes and RC Options in side-by-side boxes and writes each change as it is made, with no Save button. The Planner settings page packs its boxes into equal-width columns across the whole window, with a Keyboard Shortcuts box across the bottom listing every shortcut by where it works. The settings page batches layout when listing shortcuts and opening the page.

In Simplified Chinese 2, the Serial page translates matching ArduCopter and ArduPlane protocol entries for disabled ports, rangefinders, optical flow, NMEA output and scripting.

## Joystick Configuration
The Joystick configuration window opens quickly and lays out the joystick's inputs, the RC channels and the button assignments in side-by-side boxes, under a top row with the joystick, its buttons and the Elevons, Manual Control and Send Rate options. The inputs box shows every axis, slider and hat the joystick has, by the joystick's own names and the axis to choose for each, with live values, and every button lit while it is pressed, enabled or not. Each Detect button reads "Detecting..." while it listens, with no prompts: a channel takes the axis that moved most in 3 seconds, a button row the next button pressed. The send rate (25 to 100 Hz, 50 by default) sets how often the joystick is read and sent to the vehicle, each reading going out as soon as it is taken, and how often the window shows it.

## Configuration Profile Management
Save and load named configuration profiles for the Mission Planner application itself.

---

# Auto-Connect & Devices

## USB Auto-Connect
A dedicated USB auto-connect path with VID coverage for all common flight controllers (including Cube). Toast notification fires when a device auto-connects. Auto-connect is disabled while flashing firmware to avoid races.

## ELRS
ELRS airport support added.

---

# Mode Selector & Vehicle State Toolbar

## Top-Bar Mode Selector
A compact mode selector lives in the top menu bar. Users pin the modes they want as toolbar buttons (persisted in `ModeSelectorPinned`); only the pins the connected vehicle has show, so a plane's FBWA stays off a copter's toolbar and comes back with the plane. The dropdown shows the vehicle's configured `FLTMODE1`–`FLTMODE6` (`MODE1`–`MODE6` on Rover) in a "Configured modes" section on top, whose remembered **Pin All** option puts them all first on the toolbar ahead of the user's own pins, then the full "Flight modes" list with favorite stars, sized to the list up to 640 px and scrolling where the window is shorter; the configured section refreshes on connection, active vehicle changes, and flight-mode parameter updates. The selector auto-sizes based on available space and hides when not connected.

## Vehicle State Toolbar
Arm/disarm indicator and a clickable GPS status popup with detailed real-time telemetry, with values that update live.

---

# ADS-B

- **Enhanced Simplified Chinese setup.** The ADS-B hardware type and avoidance rows show localized labels and descriptions for matching ArduCopter and ArduPlane metadata and wrap within the visible settings pane.
- Built-in **ADS-B HTTP endpoint**
- Aircraft type & category fetched from the API
- Sprites updated to **tar1090** style
- Distance ranges adjusted to 1, 5, 10 km
- Enhanced tooltip with altitude delta and smart distance formatting
- Speech callouts of proximate aircraft
- Emitter category support; squawk fixes
- Live traffic from **[adsb.fi](https://adsb.fi)** by default, about once a second (personal, non-commercial use); adsb.lol or any other ADSBExchange-style API can be used instead
- **Smooth traffic motion:** aircraft glide along their track between feed updates on the 2D and 3D maps instead of jumping

---

# Dashboard / QuickView

## Editing Workflow
- Drag-and-drop reordering of items
- Right-click → Edit option for individual items
- Overhauled edit dialog with categorization and search
- The Quick tab pops out into its own window

## Display Modes
- **Gauge display mode** for any dashboard item
- 270° gauges with blinking on out-of-range values
- Minimum 25% panel sizes enforced
- Battery `Wh` used and `Wh/km` available as Quick tab metrics

## Defaults & Persistence
Sensible default Quick tab options on first run; reset and reset-all per-item; loiter radius increments by 10 instead of 1.

---

# Mission Planning

## Upstream Mission Features Included
The WPOverlay2 rendering pipeline with its MissionStyleEditor, `MissionSegmentizer` arcs, `GMapRoute` arrow modes, `GMapMarkerWP` marker types with centred text, the plane return-path command, and correct `DO_LAND_START` Z units.

## Fork Additions
- **Local plan preview** opens paired read-only 2D and 3D views from PLAN with Ctrl+M and checks the selected offline elevation evidence. The enhanced Simplified Chinese shortcut help shows the description in both Chinese and English.
- **Terrain profile** along the foot of the PLAN map: the mission's altitude in the theme's accent over the ground under its route, with its length, peak and least clearance, places it goes below the terrain in red, and a readout and map marker for the point under the pointer; it folds to a slim bar, and takes the place of upstream's Map Tool → Elevation Graph dialog
- The terrain profile shows the rally points in purple, at the route's nearest point or, without a mission, along a line through them, and follows spline legs along the map's curve
- While connected, the terrain profile shows the vehicle's fence: the ceiling and floor (red when it will hold to them, grey when off or not in `FENCE_TYPE`) and where the route crosses the fence circle, which the PLAN map draws too; points outside the fence are ringed in red and named in its header (after upstream PR [#3813](https://github.com/ArduPilot/MissionPlanner/pull/3813))
- The terrain profile zooms with a dragged box or the mouse wheel and pans with Ctrl+drag, keeping the zoom while the plan is edited; it resizes from its top edge, and a double-click on its header makes it tall
- **Center to Vehicle** button
- **Clear all** in PLAN tab; clear-path from FlightData
- 2D ↔ 3D map waypoint sync
- Improved mission table UI
- "Load waypoints on connect" loads them without forcing a switch to the PLAN tab
- No "New Mission Overlay" announcement when the PLAN tab opens; Edit Style and Use Legacy Overlay live in the map menu

---

# Map (2D) UX

- **Double-click "Fly to Here"** for one-click GUIDED-mode entry, with a persistent enable toggle
- **Tools button** on map for the former "temp" / `Ctrl+F` window
- **Propagation Settings** accessible from the map (`Ctrl+W`)
- **Find Location** added to the PLAN tab
- **Offline Maps** button on the PLAN tab (see [Offline Maps](#offline-maps) below)
- Custom SITL locations; Woodley default
- Larger fonts on Sats/HDOP labels with new VDOP readout
- Zoom buttons and scale bar on map
- Smooth dragging on the DATA map, and an autopan that glides after the vehicle instead of jumping every few seconds
- Animated zoom on the maps: the mouse wheel, zoom slider, zoom box and zoom buttons ease to the new level, about the centre of the view
- An **(i)** button in the DATA map's corner toggles the legend of the vehicle's lines (Current Heading, Direction to WP, Target Heading, Ground Track)
- With several vehicles connected, the ones not selected are drawn at half opacity without their lines; Config > Planner's secondary display style can show them solid or hide them
- Map footer options stay vertically aligned, size to the current font and wrap within narrow map panes
- Auto-pan on parameter button swap

---

# Offline Maps

Built for air-gapped use. Opened from the **Offline Maps** button next to Find Location on the PLAN tab.

## The Window
- Lists every map area that has been downloaded into the tile cache: name, map source, zoom range, tiles on disk against tiles expected (with coverage %), and size on disk. Counting runs in the background.
- Selecting an area shows a **preview composited from its own cached tiles** at the highest zoom that fits a 4×4 tile grid, cropped to the area. Tiles missing from disk appear hatched, so coverage gaps are visible at a glance. Below the preview: size in km, tile counts, a coverage bar, size on disk, date added and where the area came from.
- Modeless, so the map stays usable: pan, or hold ALT and drag to select an exact area, then click **Download…**.
- All actions on one row: Download…, Show on Map, Rename, Export…, Import…, Delete (optionally deleting the tiles too), Refresh, Open Folder.

## Downloads
- **Download…** fetches the current map view, or the ALT-selected area if there is one, through the existing zoom-range prompt and tile prefetcher, then records the area.
- Right-click → **Prefetch** downloads are recorded as areas as well, so the existing workflow shows up in the list.
- Areas are kept in `gmapcache\offlinemaps.json` next to the tiles.

## `.mappack` Files
- A `.mappack` is a zip holding `manifest.json` (the area entries) plus `tiles/{provider}/{zoom}/{y}/{x}.jpg`, the same layout the tile cache uses on disk. Importing copies tiles into the cache and keeps any already present. The file can also be unpacked by hand into `gmapcache\TileDBv3\en\` if the app is unavailable.
- Tiles are stored uncompressed (JPEGs don't shrink), so export is fast; overlapping areas share tiles within one pack.
- Packs without a manifest import too; their areas are derived from the tile extents.
- Entry paths are validated on import, so a crafted pack cannot write outside the cache folder. Tiles for a map source that isn't installed are copied with a warning.

---

# Reliability, Performance & Threading

- `SuspendLayout`/`ResumeLayout` and async loading on heavy tabs (Tuning, Params, Dashboard) to eliminate UI stalls
- Faster, smoother docking/undocking of flight modes panel
- The DATA map only keeps the no-fly zones near the view, so zooming and panning stay fast with the worldwide zone files loaded
- Increased debouncing on 2D→3D map sync
- Robust video start/stop handling: stopped GStreamer and MJPEG video stays stopped, even when stopped while still connecting, and an unreachable MJPEG stream is retried once a second
- Resilient QuickView state under churn

---

# Reliability Fixes Over Upstream

Behaviour that differs from upstream because the fork fixed it:

- The 3D map doesn't hit the intermittent `Destination array was not long enough` crash
- Connecting or loading params doesn't crash when the progress dialog closes before it finishes
- The Windows SITL download dialog can cancel an in-progress download and retry after failure
- A silent TCP connection reports that no MAVLink heartbeat arrived
- HUD text always draws the right characters; upstream's OpenGL HUD can show "FAILSAFE" as "FAI AFE" or an altitude as "SS"
- SITL starts with home at the ground height of the chosen point, so terrain readings match ([#28](https://github.com/Titan-Dynamics/TitanPlanner/issues/28))
- The Messages tab keeps updating on long flights, keeps your place when scrolled up, and has a right-click **Clear Messages** ([#23](https://github.com/Titan-Dynamics/TitanPlanner/issues/23))
- Battery monitor calibration handles DroneCAN and other digital monitors: voltage Calc explains they are calibrated on the device, and current Calc scales `BATTx_CURR_MULT` ([#27](https://github.com/Titan-Dynamics/TitanPlanner/issues/27))
- The EKF status window keeps working on long sessions instead of failing with a GDI+ error ([#31](https://github.com/Titan-Dynamics/TitanPlanner/issues/31))
- SSH (terminal, SCP/SFTP log download, Solo tools) uses SSH.NET 2026, with current key exchanges and ciphers and the `ScpClient` security fixes (upstream PR [#3729](https://github.com/ArduPilot/MissionPlanner/pull/3729))
- The Actions tab's **Parachute_Release** releases the parachute; upstream's Do_Parachute sends it as Disable, which turns the parachute off until a reboot (upstream PR [#3854](https://github.com/ArduPilot/MissionPlanner/pull/3854))
- The Actions tab's commands send the reserved param3 as 0 (Preflight_Calibration still sets it); upstream sends 1, which an autopilot strict about reserved params refuses and Loiter_Unlim reads as a 1 m radius (upstream PR [#3853](https://github.com/ArduPilot/MissionPlanner/pull/3853))
- The initial parameters calculator's after-flight advice matches the vehicle: on Copter 4.7 `PSC_D_ACC_P` / `PSC_D_ACC_I` at 0.1 / 0.2 × `MOT_THST_HOVER` (upstream gives the older gains' values, ten times too high), and the `Q_` names on QuadPlanes (upstream PR [#3829](https://github.com/ArduPilot/MissionPlanner/pull/3829))
- ADS-B from adsb.lol works (it requires a User-Agent) and stays within its rate limit
- Elevation (SRTM) lookups are thread-safe and never block the UI behind a slow load
- The Full Parameter List opens without crashing, and Flight Modes populates its `RCx_OPTION` lists on load
- Starting a camera that another program holds open fails gracefully instead of crashing
- Dashboard items repaint after context-menu edits, the panel never outgrows its tab, and the default layout has no duplicate "distance to home"
- The 3D map's nav-bearing line points at the actual waypoint, and the PLAN and DATA maps stay in sync
- Aborting a script when none is running is a no-op rather than a crash
- With Bluetooth on, the scan for Bluetooth telemetry radios doesn't crash the app as it finishes
- Servo Output's function dropdown shows the real value for REAL32-stored integer params such as `SERVOn_FUNCTION`; upstream truncates and can show the option below (Gripper for LandingGear)
- Firmware flashing and the installer/release zip work on current .NET builds
- Builds cleanly in Visual Studio 2022 and with `dotnet build` / `dotnet test`

---

# Auto-Update Pipeline

## CI Workflow
GitHub Actions builds Release and Debug, packages an MSI (`TitanPlanner-Installer.msi`) and zip, computes `checksums.txt` and `version.txt`, and publishes:
- A **`development-build`** prerelease on every push to `development`
- A **`TitanPlanner-<version>`** stable release on every push to `master`
- Each release's notes list every commit since the last `TitanPlanner-*` release (for the development build, everything it has that the newest release doesn't, so they read as the next release's would), with the fork's commits first and the commits brought in from upstream in a collapsed section. The same notes are published as the release's `ChangeLog.txt`. `.github/scripts/release-notes.sh <development|master>` previews them locally
- Upstream's Linux and macOS workflows build here too, but their `linux-latest` / `osxlatest` prereleases are only published from the ArduPilot repository, so this fork's Releases page stays limited to the two channels above

## In-App Updater
Reads `version.txt` from the channel URL (stable or beta) and compares as `System.Version`. When a newer build exists it streams only the files that differ straight out of the release zip (`TitanPlanner.zip`) with HTTP range requests, checks each file's MD5 against `checksums.txt`, then hands off to `Updater.exe` for the in-place swap, which waits for the planner to exit first. Both channels use the same path. A development build checks the development channel on every launch, so a new dev build is offered as soon as it's published; a release offers a newer release once a day. Turning on Beta Updates checks for a development build right away. The Updates box in Planner settings shows the running build, its date and how many releases behind the latest it is, and whether a newer development build is out. The "update found" prompt's ChangeLog link opens that release's notes. The splash screen and title bar show the single build-stamped version (e.g. `1.3.9615.29424`) that the updater compares against.

---

# Installation & Data Folders

## Its Own Product
The MSI installs **TitanPlanner** as a product of its own: `Program Files\TitanPlanner`, a TitanPlanner Start-menu folder and uninstall entry, and its own Windows upgrade code. Log file associations use `TitanPlanner.*` ProgIds, and the window title reads "TitanPlanner".

Older TitanPlanner installers used the identity of stock ArduPilot Mission Planner. The TitanPlanner MSI removes such an install only when it is TitanPlanner, recognised by `TitanDynamics.mpsystheme` in `Program Files (x86)\Mission Planner`, so upgrading from an older TitanPlanner needs no manual uninstall while a stock Mission Planner install is left alone. An older TitanPlanner installed to a custom folder is not detected and stays installed alongside. Nothing removes TitanPlanner except its own uninstaller: stock Mission Planner's installer and the NextVision edition install alongside it.

## Its Own Data Folders
Settings, logs, map tiles, offline maps, elevation data and caches live in `ProgramData\TitanPlanner` and `Documents\TitanPlanner` instead of the `Mission Planner` folders shared with stock Mission Planner. On first launch TitanPlanner copies everything over from the `Mission Planner` folders: settings and configuration profiles before startup continues, and the rest (which can be gigabytes of map tiles) on a low-priority background thread that resumes on the next launch if interrupted. Nothing is moved or deleted, files already in the new folders are never overwritten, and if the disk lacks space for the copy it says so and retries on a later launch.

---

# Misc UX

- **Reboot Vehicle** button in the Actions tab; global **`Ctrl+R`** shortcut to reboot autopilot
- "Don't show again" option on the param-missing dialog, info dialogs, the failsafe-mode-change warning, and the ground-station-log dialog
- Param write toast notifications
- The mouse wheel scrolls the page past a dropdown instead of changing it; an open dropdown's list still scrolls
- Actions tab laid out as a flow layout with the payload controls alongside, an **Aux Functions** box (four rows that each run a chosen aux function Low / Mid / High) and **Servos** and **Relays** boxes side by side below them, in place of upstream's Aux Function and Servo/Relay tabs. All four auxiliary rows and their position buttons fit the Actions sidebar, and the picker sizes its list to the option labels in each interface language. Enhanced Chinese adds bilingual captions for verified options such as rangefinder, geofence, ADS-B avoidance, precision loiter, and proximity avoidance.
- Revamped Telemetry Log tab
- Logs tab combining Dataflash + Telemetry views
- **Open Log Folder** button in the Log Downloader
- **Copy** button on the error dialog: puts the error and the build version on the clipboard for pasting into a report
- Custom upgrade-path logic so existing original Mission Planner users transition cleanly to the Titan Dynamics edition (theme, default tab visibility, settings migration)
- No console window behind the main exe
- The top menu highlights the screen being shown, including after SITL starts and on connect

---

# Upstream Base

The fork tracks `upstream/master` and currently includes upstream as of 2026-10-25. Where the two conflict, the fork keeps its own UI (HUD layout, Actions tab, Motor Setup, Battery Monitor, Radio Calibration, themed tabs) and takes upstream's fixes. Upstream capabilities in this build that users may notice:

- 32-bit MAVLink system IDs everywhere (GCS id, vehicle lists, map markers)
- Plugins can add actions to the Actions tab dropdown and draw on the HUD (`OnCustomPaint`)
- MAVFtp: recursive folder delete, file modification dates, and a Dokan driver check before mounting
- A hardened built-in HTTP server: connection limits, no path traversal, guided-mode endpoint limited to localhost; `[link;...]` markup only opens http(s) targets
- NTRIP GGA sent from the live vehicle position
- Packaged Linux builds (`Linux/build.sh`, `run.sh`) and a touch-friendly main menu on Linux
- The WPOverlay2 mission pipeline, `MissionSegmentizer` arcs, and `ThemeManager` theming of ListBox/PropertyGrid
- Correct behaviour on Turkish-locale systems for `.BIN` log detection, KMZ export and mode changes by name; MSI requires .NET Framework 4.7.2
- Link quality counts reordered MAVLink packets (UDP over LTE, Starlink, VPNs) as received, so the HUD shows the real loss
- The RF Map outline (Ctrl+W) shows the real line-of-sight range at the aircraft's current height
- Mission, fence and rally uploads don't send the vehicle an extra MISSION_ACK
- A WinForms firmware picker with filters for platform, vehicle type, release and version
- MAVLink mirrors (MAVLink Output) can be added and stopped safely while connected, and a TCP listener accepts a new client without crashing
- Saved POIs load once, without duplicates, and are never overwritten by a failed read
- tlog playback selects the vehicle rather than the recording GCS; the PLAN home box shows altitude in display units
- COM port lists survive misbehaving Bluetooth drivers; signed driver for Pixhawk 6C
- SkiaSharp 3 on the desktop and faster drawing on Linux/Mono; Altitude Angel is removed

## Localized branding

- Upper-right brand image provides separate ArduPilot and localization-maintainer GitHub links.
