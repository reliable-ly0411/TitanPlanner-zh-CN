#!/usr/bin/env python3
"""Build the reviewed ArduPilot STATUSTEXT matcher and offline replay vectors."""
import argparse
import json
import re
import string
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CATALOG = ROOT / "localization/zh-Hans/ardupilot-status-catalog.json"
OUTPUT = ROOT / "ExtLibs/ArduPilot/Mavlink/ArduPilotStatusTextCatalog.Data.cs"
UI = ROOT / "localization/zh-Hans/code-translations.json"
FORMAT = re.compile(r"%([-+ #0]*)(\d*)(?:\.(\d+))?(h{1,2}|l{1,2})?([diufscxX%])")
# The old HAL formats large finite %f arguments with a scientific exponent.
_LEGACY_EKF_DECIMAL_TENTH = r"-?(?:(?:0|[1-9][0-9]{0,5})\.[0-9]|[1-9][0-9]{6}\.|[1-9]\.[0-9]e\+(?:0[7-9]|[12][0-9]|3[0-8]))"
FIELDS = {
    "battery": ("[1-9]", "2"),
    "compass_number": ("[1-3]", "2"),
    "barometer_instance": ("[1-3]", "2"),
    # Only completed, simple filenames in the official SITL local script directory.
    "lua_local_display_file": (r"[.]/scripts/[A-Za-z0-9_][A-Za-z0-9_.-]{0,62}[.]lua", "./scripts/test.lua"),
    "lua_board_display_file": (r"/APM/scripts/[A-Za-z0-9_][A-Za-z0-9_.-]{0,62}[.]lua", "/APM/scripts/test.lua"),
    "lua_rom_display_file": (r"@ROMFS/scripts/[A-Za-z0-9_][A-Za-z0-9_.-]{0,62}[.]lua", "@ROMFS/scripts/test.lua"),
    "lua_int32": (
        r"(?:0|-2147483648|-?(?:[1-9][0-9]{0,8}|1[0-9]{9}|20[0-9]{8}|21[0-3][0-9]{7}|"
        r"214[0-6][0-9]{6}|2147[0-3][0-9]{5}|21474[0-7][0-9]{4}|214748[0-2][0-9]{3}|"
        r"2147483[0-5][0-9]{2}|21474836[0-3][0-9]|214748364[0-7]))", "-12"),
    "lua_invalid_delay_type": (r"[0-24-8]", "4"),
    "lua_invalid_function_type": (r"[0-57-8]", "5"),
    "lua_invalid_return_count": (r"(?:[134-9]|[1-9][0-9]{1,8})", "3"),
    "log_file_io_operation": (r"(?:disk_space_avail|write|close|fsync)", "write"),
    "rc_aux_channel": (r"(?:[1-9]|1[0-6])", "8"),
    "arming_channel": (r"(?:[1-9]|[12][0-9]|3[0-2])", "2"),
    "button_pin_index": ("[1-4]", "2"),
    "relay_instance": (r"(?:1[0-6]|[1-9])", "2"),
    "button_gpio_pin": (
        r"(?:0|[1-9][0-9]?|1[01][0-9]|12[0-7]|-(?:[2-9][0-9]?|1[0-9]|1[01][0-9]|12[0-8]))",
        "12",
    ),
    "relay_gpio_pin": (
        r"(?!-1(?![0-9]))(?:0|[1-9][0-9]{0,3}|[12][0-9]{4}|3[01][0-9]{3}|32[0-6][0-9]{2}|327[0-5][0-9]|3276[0-7]"
        r"|-(?:[1-9][0-9]{0,3}|[12][0-9]{4}|3[01][0-9]{3}|32[0-6][0-9]{2}|327[0-5][0-9]|3276[0-8]))",
        "12",
    ),
    "iomcu_device_id": (r"(?:0|[1-9a-f][0-9a-f]{0,2})", "a"),
    "iomcu_revision_id": (r"(?:0|[1-9a-f][0-9a-f]{0,3})", "a"),
    "iomcu_cpu_id": (r"(?:0|[1-9a-f][0-9a-f]{0,7})", "a"),
    # Restrict peripheral text to unambiguous fields in the complete status line.
    "unicore_type": (r"UM[A-Z0-9-]{3,7}", "UM982"),
    "unicore_version": (r"[A-Za-z0-9][A-Za-z0-9._-]{0,18}", "R4.10"),
    "unicore_date": (r"(?:[A-Z][a-z]{2} +[0-9]{1,2} [0-9]{4}|[0-9]{4}-?[0-9]{2}-?[0-9]{2})", "2025-02-01"),
    "ublox_module": (r"[A-Z][A-Z0-9]{2}-[A-Z0-9]{2,4}", "ZED-F9P"),
    "ublox_protocol": (r"[0-9]{1,3}\.[0-9]{2}", "27.31"),
    "ublox_hardware": (r"[0-9A-F]{8}", "00190000"),
    "ublox_software": (r"(?=[^\r\n]{1,29}\Z)(?:(?:EXT|ROM) (?:CORE|BASE|SPG|HPG) )?[0-9]{1,3}\.[0-9]{2}(?: \([A-Za-z0-9.-]{1,12}\))?", "EXT CORE 1.00"),
    "lightware_grf": (r"GRF[A-Z0-9-]{3,12}", "GRF250"),
    "network_capture": (r"(?:eth0|ppp[0-2])\.cap", "eth0.cap"),
    "xacti_firmware": (r"[0-9]{6}b[0-9]{2}", "241231b02"),
    "xacti_datetime": (r"[0-9]{14}", "20251231120500"),
    "xacti_parameter": (r"[A-Za-z][A-Za-z0-9_]{0,15}", "FocusMode"),
    "xacti_value": (r"[A-Za-z0-9][A-Za-z0-9_.-]{0,30}", "v2.0"),
    "camera_token": (r"[A-Za-z0-9][A-Za-z0-9_.-]{0,31}", "CAM-1"),
    "camera_index": (r"[01]", "0"),
    "peripheral_byte": (r"(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])", "12"),
    "adsb_icao": (r"(?:[1-9][0-9]{0,6}|1[0-5][0-9]{6}|16[0-6][0-9]{5}|167[0-6][0-9]{4}|1677[0-6][0-9]{3}|16777[01][0-9]{2}|1677720[0-9]|1677721[0-5])", "12345"),
    "adsb_callsign": (r"[A-Z0-9][A-Z0-9 -]{0,7}", "ABC123"),
    "adsb_hardware": (r"(?:Ping200s|Ping20s|Ping200C|Ping20Z|SkyBeaconX|Ping200X|TailBeaconX)", "Ping200s"),
    "adsb_part": (r"[A-Za-z0-9][A-Za-z0-9.-]{0,14}", "ABC-123"),
    "uas_id": (r"[A-Za-z0-9][A-Za-z0-9.-]{0,19}", "ABC123"),
    "torqeedo_index": (r"[01]", "0"),
    "torqeedo_health": (r"[01]", "1"),
    "torqeedo_speed": (r"(?:0|-?(?:[1-9][0-9]{0,3}|[12][0-9]{4}|3[01][0-9]{3}|32[0-6][0-9]{2}|327[0-5][0-9]|3276[0-7])|-32768)", "900"),
    "torqeedo_tenth": (r"-?(?:0|[1-9][0-9]{0,4})\.[0-9]", "24.1"),
    "gps_receiver": ("[12]", "2"),
    "proximity_instance": ("[1-5]", "2"),
    "rpm_instance": ("[12]", "2"),
    "airspeed_instance": ("[1-6]", "2"),
    "proximity_slot_index": ("[0-4]", "2"),
    "nonnegative_distance_tenths": (r"[0-9]{1,12}\.[0-9]", "7.5"),
    "serial_instance": ("[0-9]", "2"),
    "autotune_axis": (r"(?:Roll|Pitch|Yaw\([ED]\))", "Yaw(E)"),
    "autotune_stage": (r"(?:Rate D Up|Rate D Down|Rate P Up|Rate FF Up|Angle P Up|Angle P Down|Find Max Gains|Check Tune Frequency Response|Tune Complete)", "Rate D Up"),
    "percent": (r"(?:100|[1-9][0-9]?|0)", "75"),
    "runcam_osd_keys": ("[025]", "5"),
    "ipv4": (r"(?:(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9][0-9]|[0-9])\.){3}(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9][0-9]|[0-9])", "192.0.2.1"),
    "network_port": (r"(?:6553[0-5]|655[0-2][0-9]|65[0-4][0-9]{2}|6[0-4][0-9]{3}|[1-5][0-9]{4}|[1-9][0-9]{0,3}|0)", "14550"),
    "uint32_decimal": (r"(?:0|[1-9][0-9]{0,8}|[1-3][0-9]{9}|4[01][0-9]{8}|42[0-8][0-9]{7}|429[0-3][0-9]{6}|4294[0-8][0-9]{5}|42949[0-5][0-9]{4}|429496[0-6][0-9]{3}|4294967[01][0-9]{2}|42949672[0-8][0-9]|429496729[0-5])", "12"),
    # Named Torqeedo codes have a distinct wire message; zero means no fault.
    "torqeedo_unmapped_error_code": (
        r"(?!(?:2|5|6|7|8|21|22|23|30|32|33|41|42|43|45|46|48)(?![0-9]))"
        r"(?:[1-9][0-9]?|1[0-9]{2}|2[0-4][0-9]|25[0-5])",
        "251",
    ),
    "internal_error_line": (r"(?:6553[0-5]|655[0-2][0-9]|65[0-4][0-9]{2}|6[0-4][0-9]{3}|[1-5][0-9]{4}|[1-9][0-9]{0,3}|0)", "42"),
    "sysid": ("(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9][0-9]?|0)", "42"),
    "thruster": ("(?:1[0-6]|[1-9])", "4"),
    "mode": ("[A-Za-z][A-Za-z0-9_ /-]{0,22}", "ALT_HOLD"),
    "parameter": ("[A-Z][A-Z0-9_]{0,15}", "EK3_ENABLE"),
    "message_id": ("[A-Z][A-Z0-9_]{0,49}", "NAV_CONTROLLER_OUTPUT"),
    "home_latitude": (r"-?(?:(?:[0-9]|[1-8][0-9])\.[0-9]{1,6}|90\.0{1,6})", "-12.34568"),
    "home_longitude": (r"-?(?:(?:[0-9]|[1-9][0-9]|1[0-7][0-9])\.[0-9]{1,6}|180\.0{1,6})", "123.4568"),
    "home_altitude_m": (r"-?(?:0|[1-9][0-9]{0,7})\.[0-9]{1,2}", "-19.30"),
    "rangefinder_number": (r"(?:[1-9]|10)", "2"),
    "rangefinder_hex_number": (r"[1-9A]", "2"),
    "prearm_gyro_index": (r"[0-4]", "1"),
    "prearm_nonnegative_hz_six_decimals": (r"(?:0|[1-9][0-9]{0,11})\.[0-9]{6}", "12.250000"),
    "prearm_fft_hz": (
        r"(?:0|[1-9][0-9]{0,3}|[12][0-9]{4}|3[01][0-9]{3}|32[0-6][0-9]{2}|327[0-5][0-9]"
        r"|3276[0-7])",
        "120",
    ),
    "prearm_gyro_loop_threshold": (
        r"(?:0|[1-9][0-9]{0,4}|1(?:0[0-9]{4}|1[0-6][0-9]{3}|17[0-8][0-9]{2}|179[0-5][0-9]"
        r"|1796[0-3]))",
        "720",
    ),
    # Copter 3.6.12 mode_autotune.cpp reports progress against four passes.
    # Preserve the decimal text from its legacy formatter (e.g. 5.000000, 10.00000).
    "legacy_autotune_success": (r"[0-3]", "2"),
    "legacy_autotune_gain": (r"[0-9]\.[0-9]{6}", "0.146252"),
    "legacy_autotune_level": (r"(?:[0-9]\.[0-9]{6}|[1-9][0-9]\.[0-9]{5})", "12.37500"),
    "legacy_ekf_drift_m": (r"(?:[0-9]\.[0-9]|10\.0)", "4.2"),
    "legacy_ekf_threshold_tenth": (r"-?(?:0|[1-9][0-9]{0,3})\.[0-9]", "3.0"),
    "legacy_ekf_vertical_speed": (r"[0-9]\.[0-9]{2}", "1.25"),
    "legacy_ekf_horiz_or_speed_accuracy": (r"(?=[^\r\n]{1,23}$)" + _LEGACY_EKF_DECIMAL_TENTH, "12.5"),
    "legacy_ekf_vertical_accuracy": (r"(?=[^\r\n]{1,24}$)" + _LEGACY_EKF_DECIMAL_TENTH, "12.5"),
    "legacy_ekf_hdop": (r"(?:2\.[5-9]|[3-9]\.[0-9]|[1-9][0-9]\.[0-9]|(?:[1-5][0-9]{2}|6[0-4][0-9]|65[0-4])\.[0-9]|655\.[0-3])", "3.4"),
    "legacy_ekf_sat_count": (r"[0-5]", "4"),
    "legacy_ekf_mag_first": (r"(?=[^\r\n]{1,22}$)" + _LEGACY_EKF_DECIMAL_TENTH, "1.7"),
    "legacy_ekf_mag_second": (_LEGACY_EKF_DECIMAL_TENTH, "0.8"),
    "generator_unknown_bit": (r"(?:[5-9]|1[0-5])", "15"),
    "generator_heat_percent": (r"-?(?:0|[1-9][0-9]{0,6}|[1-9]e\+(?:0[7-9]|[12][0-9]|3[0-8]))", "78"),
    "ie2400_prearm_error": (r"(?:10|11|20|21|30|31|32|33|40)", "32"),
    "ie650_prearm_bits": (r"[1-9a-f][0-9a-f]{0,6}", "200000"),
    "prearm_motor_output_index": (r"(?:[1-9]|1[0-2])", "12"),
    "prearm_extended_motor_output_index": (r"(?:1[3-9]|2[0-9]|3[0-2])", "32"),
    "prearm_motor_spin_min": (
        r"(?:(?:0\.(?:30|3[1-9]|[4-9][0-9])|[1-9][0-9]{0,6}\.[0-9]{2})|[1-9]\.[0-9]{2}e\+(?:0[7-9]"
        r"|[12][0-9]|3[0-8]))",
        "0.35",
    ),
    "prearm_pos_gain": (r"(?:NE_POS_P|D_POS_P|D_VEL_P|D_ACC_[PI])", "NE_POS_P"),
    "prearm_attitude_gain_positive": (r"(?:ANG_(?:PIT|RLL|YAW)_P|RAT_(?:PIT|RLL|YAW)_[PI])", "RAT_RLL_P"),
    "prearm_rate_gain_nonnegative": (r"RAT_(?:PIT|RLL|YAW)_[PID]", "RAT_YAW_D"),
    "autorotation_rpm_instance": (r"(?:12[0-8]|1[01][0-9]|[1-9][0-9]?)", "2"),
    "fettec_esc_count": (r"(?:2[0-4]|1[0-9]|[1-9])", "2"),
    "fettec_invalid_pole_count": (r"(?:[01]|12[89]|1[3-9][0-9]|2[0-4][0-9]|25[0-5])", "1"),
    "dronecan_native_node_index": (r"(?:12[0-5]|1[01][0-9]|[1-9][0-9]?)", "125"),
    "piccolocan_actuator_index": (r"(?:1[0-6]|[1-9])", "16"),
    "ahrs_difference_degrees": (r"(?:[0-9]|[1-9][0-9]|1[0-7][0-9]|180)", "27"),
    "prearm_ekf_source_set": (r"[1-3]", "2"),
    "prearm_ekf_first_three_core": (r"[0-2]", "2"),
    "prearm_ekf_first_three_core_one_based": (r"[1-3]", "3"),
    "prearm_ekf_horizontal_innovation": (r"(?!-|[01]\.)" + _LEGACY_EKF_DECIMAL_TENTH, "2.5"),
}
FIELDS["gpio_pin_number"] = FIELDS["sysid"]
FIELDS["rangefinder_input_pin"] = FIELDS["button_gpio_pin"]
FIELDS["prearm_uint16_hz"] = FIELDS["network_port"]
FIELDS["prearm_nonzero_uint32"] = (r"(?!0)" + FIELDS["uint32_decimal"][0], "12")
FIELDS["generator_delay_ms"] = (r"(?![0-9]{1,3}ms|1[0-9]{3}ms|2000ms)" + FIELDS["uint32_decimal"][0], "2001")
FIRMWARE_TYPES = {"DEV": 0, "BETA": 128, "OFFICIAL": 255}


def csharp(value):
    return json.dumps(value, ensure_ascii=False)


def compile_format(text, overrides):
    """Keep format literals literal and capture only typed value fields."""
    pattern = []
    key = []
    example = []
    values = []
    offset = 0
    field = 0
    while (start := text.find("%", offset)) >= 0:
        literal = text[offset:start]
        pattern.append(re.escape(literal))
        key.append(literal)
        example.append(literal)
        token = FORMAT.match(text, start)
        if not token:
            raise ValueError(f"Unsupported printf field in {text!r}")
        flags, width, precision, length, kind = token.groups()
        offset = token.end()
        if kind == "%":
            pattern.append("%")
            key.append("%")
            example.append("%")
            continue

        override = overrides[field] if field < len(overrides) else None
        field += 1
        if isinstance(override, str) and override.startswith("=") and kind in "sc":
            fixed = override[1:]
            pattern.append(re.escape(fixed))
            key.append(fixed)
            example.append(fixed)
            continue
        if override == "same_as_previous":
            if not values or kind not in "diu" or flags or width or length or precision is not None:
                raise ValueError(f"Invalid repeated integer field in {text!r}")
            grammar, sample = rf"\{len(values)}", values[-1]
        elif override in FIELDS:
            grammar, sample = FIELDS[override]
        elif override:
            raise ValueError(f"Unknown field override {override!r}")
        elif kind in "diu":
            grammar = ("-?" if kind != "u" else "") + "[0-9]{1,10}"
            sample = "3" if kind == "u" else "17"
        elif kind in "xX":
            if length or precision is not None or flags not in ("", "0") or (width and flags != "0"):
                raise ValueError(f"Unsupported hexadecimal field in {text!r}")
            digits = "0-9a-f" if kind == "x" else "0-9A-F"
            min_width = int(width or 1)
            if min_width > 8:
                raise ValueError(f"Unsupported hexadecimal width in {text!r}")
            grammar = rf"[{digits}]{{{min_width},8}}"
            sample = ("a" if kind == "x" else "A").rjust(min_width, "0")
        elif kind == "f":
            decimals = 6 if precision is None else int(precision)
            if decimals > 9:
                raise ValueError(f"Unsupported decimal precision in {text!r}")
            grammar = "-?[0-9]{1,12}" + (rf"\.[0-9]{{{decimals}}}" if decimals else "")
            sample = "-3" + (f".{('25' * 5)[:decimals]}" if decimals else "")
        else:
            raise ValueError(f"Unbounded printf field in {text!r}; choose a reviewed field type or literal")
        if width and "0" not in flags:
            if int(width) > 12:
                raise ValueError(f"Unsupported width in {text!r}")
            grammar = rf" {{0,{max(0, int(width) - 1)}}}" + grammar
        pattern.append("(" + grammar + ")")
        key.append("{" + str(len(values)) + "}")
        values.append(sample)
        example.append(sample)
    literal = text[offset:]
    pattern.append(re.escape(literal))
    key.append(literal)
    example.append(literal)
    if len(overrides) > field:
        raise ValueError(f"Unused field override in {text!r}")
    return "".join(pattern), "".join(key), "".join(example), values


def build(catalog, translations):
    lines = [
        "// Generated by scripts/localization/build_ardupilot_status_catalog.py.",
        "using System.Collections.Generic;",
        "",
        "namespace MissionPlanner",
        "{",
        "    internal static partial class ArduPilotStatusTextCatalog",
        "    {",
        "        private static Dictionary<(Family, uint, string), int> CreateBuildIndex() =>",
        "            new Dictionary<(Family, uint, string), int>",
        "            {",
    ]
    for index, info in enumerate(catalog["builds"]):
        family, version, kind, commit, tag = info
        major, minor, patch = (int(v) for v in version.split("."))
        # Copter 3.6.12 GCS_Common.cpp:1505-1506 copies seven digits, then NUL.
        # Match the actual eight bytes for this build without prefix matching.
        wire_hash = commit[:8]
        if commit == "cb570c06ec522567e527e45c99d8c1078d25beaf" and family == "Copter" and version == "3.6.12" and kind == "OFFICIAL":
            wire_hash = commit[:7] + "\0"
        lines.append(f'                [(Family.{family}, 0x{major:02x}{minor:02x}{patch:02x}{FIRMWARE_TYPES[kind]:02x}u, '
                     f'{csharp(wire_hash)})] = {index}, // {tag}')
    lines.extend(["            };", ""])
    speech_fixtures = rule_table(lines, "CreateRules", catalog["rules"], catalog["build_sets"], catalog, translations)
    lines.append("")
    display_fixtures = rule_table(lines, "CreateDisplayRules", catalog.get("display_rules", []),
                                  catalog.get("display_build_sets", []), catalog, translations)
    lines.extend(["    }", "}", ""])
    return "\n".join(lines), speech_fixtures, display_fixtures


def rule_table(lines, name, rules, build_sets, catalog, translations):
    lines.extend([f"        private static StatusRule[][] {name}()", "        {"])
    for index, indices in enumerate(build_sets):
        if indices != sorted(set(indices)) or not indices or indices[-1] >= len(catalog["builds"]):
            raise ValueError(f"Invalid set of firmware builds at {index}")
        values = ", ".join(str(i) for i in indices)
        lines.append(f"            var builds{index} = new[] {{ {values} }};")
    lines.extend(["            return new[]", "            {"])
    fixtures = []
    for severity in range(8):
        severity_rules = [r for r in rules if r["severity"] == severity]
        if not severity_rules:
            lines.append("                System.Array.Empty<StatusRule>(),")
            continue
        lines.extend(["                new[]", "                {"])
        for rule in severity_rules:
            pattern, key, sample, args = compile_format(rule["format"], rule.get("fields", []))
            if key not in translations:
                raise ValueError(f"Missing localized resource for {key!r}")
            translated = translations[key]
            fields = {field for _, field, spec, conv in string.Formatter().parse(translated) if field is not None}
            if fields != {str(i) for i in range(len(args))}:
                raise ValueError(f"Translation does not retain exactly the fields in {key!r}")
            vehicle = rule.get("vehicle_type")
            if vehicle is not None and not re.fullmatch(r"[A-Z][A-Z0-9_]*", vehicle):
                raise ValueError(f"Invalid vehicle constraint for {key!r}")
            constraint = f", MAVLink.MAV_TYPE.{vehicle}" if vehicle else ""
            lines.append(f"                    new StatusRule({csharp(pattern)}, {csharp(key)}, "
                         f"builds{rule['build_set']}{constraint}),")
            fixtures.append([severity, sample, translated.format(*args), build_sets[rule["build_set"]]])
        lines.extend(["                },"])
    lines.extend(["            };", "        }"])
    return fixtures


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--fixtures", type=Path)
    args = parser.parse_args()
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    translations = json.loads(UI.read_text(encoding="utf-8"))
    source, fixtures, display_fixtures = build(catalog, translations)
    if args.check:
        if OUTPUT.read_text(encoding="utf-8") != source:
            raise SystemExit("ArduPilot STATUSTEXT matcher needs regeneration")
    else:
        OUTPUT.write_text(source, encoding="utf-8")
    if args.fixtures:
        args.fixtures.write_text(json.dumps({"builds": catalog["builds"], "cases": fixtures,
                                           "display_cases": display_fixtures},
                                           ensure_ascii=False, separators=(",", ":")) + "\n", encoding="utf-8")
    print(f"ArduPilot STATUSTEXT: {len(catalog['builds'])} builds, {len(fixtures)} rules, "
          f"{sum(len(f[3]) for f in fixtures)} build-specific replay vectors, "
          f"{len(display_fixtures)} display-only rules, {sum(len(f[3]) for f in display_fixtures)} display vectors")


if __name__ == "__main__":
    main()
