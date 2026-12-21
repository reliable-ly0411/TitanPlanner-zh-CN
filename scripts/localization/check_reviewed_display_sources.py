#!/usr/bin/env python3
"""Check reviewed presentation identities without rewriting receiver code."""
import argparse
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CATALOG = ROOT / "localization/messages/reviewed-display-sources.v1.json"
SOURCES = ROOT / "ExtLibs/ArduPilot/Mavlink"
CONTEXT = "MessageDisplayContext.cs"
MODERN = "Px4EventDisplay.Catalogs.cs"
EARLIER = "Px4EventDisplay.EarlierCatalogs.cs"

# Each tuple is a lookup key. A Type 4 CRC alone, a release tag alone, and an
# event ID without its severity can all legitimately occur more than once.
KEYS = {
    "directVersions": ("id",),
    "px4PinnedBuilds": ("id",),
    "catalogReviews": ("general", "type4"),
    "earlierCatalogProfiles": ("general", "type4"),
    "earlierEventProfiles": ("eventId", "severity"),
}


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"Duplicate JSON key: {key}")
        result[key] = value
    return result


def load_catalog(path):
    data = json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique_object)
    if not isinstance(data, dict) or set(data) != set(KEYS) | {"schemaVersion", "importedFrom"}:
        raise ValueError("Unexpected display catalog sections")
    if type(data["schemaVersion"]) is not int or data["schemaVersion"] != 1:
        raise ValueError("Expected display schema version 1")
    origin = data["importedFrom"]
    if not isinstance(origin, str) or not re.fullmatch("[0-9a-f]{40}", origin):
        raise ValueError("Expected full import commit ID")
    return data


def single_match(pattern, text, name):
    matches = list(re.finditer(pattern, text))
    if len(matches) != 1:
        raise ValueError(f"{name}: expected one source block, found {len(matches)}")
    return matches[0]


def table(text, name, pattern):
    # These initializers are flat, one entry per line. Never skip an
    # unrecognized entry, even when the other rows still match the catalog.
    block = single_match(
        rf"\b{name}\s*=\s*(?:new Dictionary<[^\n]+>\s*)?\{{([^{{}}]*)\}}\s*;", text, name)
    for line in block[1].splitlines():
        code = line.partition("//")[0].strip()
        if code:
            match = re.fullmatch(pattern, code)
            if not match:
                raise ValueError(f"{name}: unrecognized row {code!r}")
            yield match.groups()


def direct_versions(text):
    # Include the whole if/else chain, stopping before the separate replay pins.
    block = single_match(
        r"var ascii\s*=\s*Encoding\.ASCII\.GetString\(hash\);([^{}]+?)"
        r"else version\s*=\s*FindPx4SourcePinnedRelease\(ver\.flight_sw_version, hash\);",
        text, "directVersions")
    clauses = re.split(r"\s+else\s+", block[1].strip())
    for clause in clauses:
        match = re.fullmatch(
            r'if\s*\(ver\.flight_sw_version\s*==\s*(0x[0-9a-f]{8})\s*&&\s*'
            r'(?:ascii\s*==\s*"([0-9a-f]{8})"|'
            r'(BinaryPrefix|FullBinaryFingerprint)\(hash, ((?:0x[0-9a-f]{2}, )*0x[0-9a-f]{2})\))'
            r'\)\s*version\s*=\s*(\w+);', clause)
        if not match:
            raise ValueError(f"directVersions: unrecognized clause {clause!r}")
        version, ascii_hash, method, octets, token = match.groups()
        if token.isdecimal():
            identifier = int(token)
        else:
            const = single_match(rf"\bprivate const int {token}\s*=\s*(\d+);", text, token)
            identifier = int(const[1])
        if ascii_hash:
            fingerprint = {"ascii": ascii_hash}
        else:
            parts = octets.split(", ")
            prefix = method == "BinaryPrefix"
            if len(parts) != (5 if prefix else 8):
                raise ValueError(f"directVersions: wrong byte count for {token}")
            fingerprint = {"bytes3to7" if prefix else "bytes0to7": "".join(x[2:] for x in parts)}
        row = {"id": identifier, "version": version, **fingerprint}
        if not token.isdecimal():
            row["constant"] = token
        yield row


def profile_mask(value):
    if value.startswith("0x"):
        return value
    bit = int(value.split()[-1])
    if bit > 31:
        raise ValueError("Invalid earlier event profile bit")
    return f"0x{1 << bit:08X}"


def read_sources(context, modern, earlier):
    direct = sorted(direct_versions(context), key=lambda row: row["id"])
    single_match(r"private const int FirstPx4SourcePinnedRelease\s*=\s*Px4Release182\s*\+\s*1;",
                 context, "FirstPx4SourcePinnedRelease")
    start = int(single_match(r"private const int Px4Release182\s*=\s*(\d+);", context, "Px4Release182")[1]) + 1
    builds = table(context, "Px4SourcePinnedBuilds",
                   r"\((0x[0-9a-f]{8})u, (0x[0-9a-f]{16})UL, Px4SourceSensorProfile\.(\w+), "
                   r"(Px4StorageFormat\.\w+(?: \| Px4StorageFormat\.\w+)*), (0x[0-9a-f]{6})\),")
    pinned = []
    for index, (version, fingerprint, sensor, formats, tag) in enumerate(builds, start):
        pinned.append({"id": index, "version": version, "fingerprintLE": fingerprint,
                       "sensor": sensor, "storage": re.findall(r"Px4StorageFormat\.(\w+)", formats),
                       "sourceTag": tag})

    pair = r"\[\((0x[0-9a-f]{8}), (0x[0-9a-f]{8})\)\] = "
    reviews = table(modern, "CatalogReviews", pair + r"CatalogReview\.(V117|V118),")
    profiles = table(earlier, "EarlierCatalogProfiles", pair + r"1u << (\d+),")
    events = table(earlier, "EarlierEventProfiles",
                   r"\[\((0x[0-9a-f]{8}), ([0-7])\)\] = (0x[0-9A-F]{8}|1u << \d+),")
    return {
        "directVersions": direct,
        "px4PinnedBuilds": pinned,
        "catalogReviews": [{"general": g, "type4": t, "review": r} for g, t, r in reviews],
        "earlierCatalogProfiles": [{"general": g, "type4": t, "bit": int(b)} for g, t, b in profiles],
        "earlierEventProfiles": [{"eventId": e, "severity": int(s), "mask": profile_mask(m)} for e, s, m in events],
    }


def index_rows(name, rows, fields):
    if not isinstance(rows, list) or not rows:
        raise ValueError(f"{name}: expected a nonempty array")
    index = {}
    for i, row in enumerate(rows):
        if not isinstance(row, dict) or any(type(row.get(f)) not in (str, int) for f in fields):
            raise ValueError(f"{name}[{i}]: invalid key, expected {fields}")
        key = tuple(row[f] for f in fields)
        if key in index:
            raise ValueError(f"{name}: duplicate key {key}")
        index[key] = row
    return index


def check(catalog, actual):
    for name, fields in KEYS.items():
        expected = index_rows(name, catalog[name], fields)
        observed = index_rows(name, actual[name], fields)
        for key in dict.fromkeys([*expected, *observed]):
            if key not in observed:
                raise ValueError(f"{name}: missing in C# {key}")
            if key not in expected:
                raise ValueError(f"{name}: missing in manifest {key}")
            # JSON equality preserves the difference between 1, 1.0 and true.
            if json.dumps(expected[key], sort_keys=True) != json.dumps(observed[key], sort_keys=True):
                raise ValueError(f"{name} {key}: expected {expected[key]}, found {observed[key]}")

    direct, pinned = actual["directVersions"], actual["px4PinnedBuilds"]
    if [r["id"] for r in direct] != list(range(1, pinned[0]["id"])):
        raise ValueError("Missing or overlapping display version IDs")
    index_rows("directVersions", direct, ("version",))
    index_rows("px4PinnedBuilds", pinned, ("version", "fingerprintLE"))
    index_rows("event catalogs", actual["catalogReviews"] + actual["earlierCatalogProfiles"],
               ("general", "type4"))
    bits = {r["bit"] for r in actual["earlierCatalogProfiles"]}
    if max(bits) > 31:
        raise ValueError("Invalid earlier catalog profile bit")
    known = sum(1 << bit for bit in bits)
    for row in actual["earlierEventProfiles"]:
        mask = int(row["mask"], 16)
        if not mask or mask & ~known:
            raise ValueError(f"Invalid earlier profile mask: {row}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="check only (the default)")
    parser.parse_args()
    try:
        actual = read_sources(*((SOURCES / p).read_text(encoding="utf-8-sig")
                                for p in (CONTEXT, MODERN, EARLIER)))
        check(load_catalog(CATALOG), actual)
    except (ValueError, OSError) as exc:
        sys.exit(str(exc))
    print("Verified display sources:", ", ".join(f"{k}={len(v)}" for k, v in actual.items()))


if __name__ == "__main__":
    main()
