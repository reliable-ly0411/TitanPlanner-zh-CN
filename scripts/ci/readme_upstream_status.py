import datetime
import json
from pathlib import Path
import re
import subprocess
import xml.etree.ElementTree as ET

UPSTREAM = "integration/upstream-first"
COMPACT = "integration/compact-first"
LINES = ("zh-CN", "zh-CN-dev", UPSTREAM, COMPACT,
         "l10n/21-parameters", "l10n/41-messages", "l10n/68-voice",
         "fix/505-log-browser-close-20261202", "fix/mp-mirror-scoped-workflow-token")
OPTIONAL = frozenset(line for line in LINES if line == COMPACT or line.startswith("fix/"))
# These two keys are retained solely for the published SVG filenames.
OFFICIAL = {"Titanmain": "Titan-Dynamics/TitanPlanner",
            "missionmain": "ArduPilot/MissionPlanner"}
MIRRORS = tuple(OFFICIAL)
STATUS_REF = "refs/heads/readme-upstream-status"
FILENAME = "dual-upstream.svg"


def git(*args, data=None):
    return subprocess.check_output(["git", *args], input=data)


def official_master(repository):
    ref = json.loads(subprocess.check_output(
        ["gh", "api", f"repos/{repository}/git/ref/heads/master"]))
    obj = ref["object"]
    if (ref["ref"] != "refs/heads/master" or obj["type"] != "commit"
            or not re.fullmatch("[0-9a-f]{40}", obj["sha"])):
        raise ValueError(f"invalid official master ref for {repository}")
    return obj["sha"]


def read_heads():
    refs = ["refs/heads/" + line for line in LINES]
    found = {ref: sha for sha, ref in
             (line.split() for line in git("ls-remote", "--heads", "origin", *refs).decode().splitlines())}
    heads = {line: found.get("refs/heads/" + line) if line in OPTIONAL else found["refs/heads/" + line]
             for line in LINES}
    # Do not read the fork's mirror refs, even as a fallback.
    heads.update({key: official_master(repo) for key, repo in OFFICIAL.items()})
    return heads


def compare(repo, base, head):
    result = json.loads(subprocess.check_output(
        ["gh", "api", f"repos/{repo}/compare/{base}...{head}?per_page=1"]))
    counts = result["ahead_by"], result["behind_by"]
    if result["base_commit"]["sha"] != base or any(type(n) is not int or n < 0 for n in counts):
        raise ValueError("invalid GitHub comparison result")
    return counts


def collect(repo, heads=read_heads, lookup=compare):
    initial = heads()
    counts = [[lookup(repo, initial[base], initial[line]) if initial[line] else ("N/A", "N/A")
               for base in MIRRORS] for line in LINES]
    if heads() != initial:
        raise RuntimeError("compared branches changed during refresh; retaining the previous snapshot")
    return initial, counts


def short_name(line):
    return {LINES[-2]: "fix505", LINES[-1]: "fixmp"}.get(line, line.rsplit("/", 1)[-1])


def render(heads, counts, observed):
    title = "本线新增 / 落后官方 master 的提交数"
    height = str(112 + len(LINES) * 31)
    svg = ET.Element("svg", xmlns="http://www.w3.org/2000/svg", width="876", height=height,
                     viewBox=f"0 0 876 {height}", role="img")
    svg.set("aria-labelledby", "title description")
    ET.SubElement(svg, "title", id="title").text = title
    ET.SubElement(svg, "desc", id="description").text = "；".join(
        f"{line} 相对 {OFFICIAL[base]} master：领先 {ahead}，落后 {behind}"
        for line, row in zip(LINES, counts)
        for base, (ahead, behind) in zip(MIRRORS, row))
    identities = {line: heads[line] for line in LINES}
    identities.update({repo + "/master": heads[key] for key, repo in OFFICIAL.items()})
    ET.SubElement(svg, "metadata", id="source-heads").text = json.dumps(identities, sort_keys=True)
    ET.SubElement(svg, "rect", width="876", height=height, rx="8", fill="#f6f8fa")
    group = ET.SubElement(svg, "g", fill="#1f2328",
                          **{"font-family": "system-ui,sans-serif", "font-size": "15"})
    ET.SubElement(group, "text", id="snapshot-time", x="16", y="24").text = (
        "Snapshot · " + observed)
    for x, header, revision in ((16, "Branch · ahead / behind", "Source commit"),
                                (288, OFFICIAL["Titanmain"], "master · " + heads["Titanmain"][:12]),
                                (585, OFFICIAL["missionmain"], "master · " + heads["missionmain"][:12])):
        ET.SubElement(group, "text", x=str(x), y="53", **{"font-weight": "600"}).text = header
        ET.SubElement(group, "text", x=str(x), y="75", fill="#59636e").text = revision
    for index, (line, row) in enumerate(zip(LINES, counts)):
        values = (short_name(line), (heads[line] or "retired")[:10], *(f"{a} / {b}" for a, b in row))
        for x, value in zip((16, 164, 288, 585), values):
            ET.SubElement(group, "text", x=str(x), y=str(106 + index * 31)).text = value
    return ET.tostring(svg, encoding="utf-8", xml_declaration=True) + b"\n"


DIRECTIONS = (("ahead", "领先", "#0969da"), ("behind", "落后", "#a34000"))


def badge_stem(line):
    # Only upstream-first owns the four original compact-*.svg files.
    return "compact" if line == UPSTREAM else short_name(line)


def badge_names(lines):
    return tuple(f"{badge_stem(line)}-{base}-{direction}.svg"
                 for line in lines for base in MIRRORS
                 for direction, _, _ in DIRECTIONS)


BADGE_NAMES = badge_names(LINES)
PREVIOUS_FILES = {FILENAME, *badge_names(LINES[:2])}
THREE_LINE_FILES = {FILENAME, *badge_names(LINES[:3])}


def render_badge(line, base, direction, label, color, count):
    if count == "N/A":
        color = "#59636e"
    label_width = 14 + 7 * len(direction)
    width = label_width + 14 + 8 * len(str(count))
    svg = ET.Element("svg", xmlns="http://www.w3.org/2000/svg",
                     width=str(width), height="20", viewBox=f"0 0 {width} 20",
                     role="img")
    svg.set("aria-labelledby", "title")
    ET.SubElement(svg, "title", id="title").text = (
        f"{line} 相对 {OFFICIAL[base]} master：{label} {count}")
    defs = ET.SubElement(svg, "defs")
    clip = ET.SubElement(defs, "clipPath", id="badge")
    ET.SubElement(clip, "rect", width=str(width), height="20", rx="4")
    bg = ET.SubElement(svg, "g", {"clip-path": "url(#badge)"})
    ET.SubElement(bg, "rect", width=str(width), height="20", fill=color)
    ET.SubElement(bg, "rect", width=str(label_width), height="20", fill="#424a53")
    g = ET.SubElement(svg, "g", {"fill": "#fff", "font-family": "Verdana, sans-serif",
                                  "font-size": "11", "text-anchor": "middle"})
    ET.SubElement(g, "text", x=str(label_width / 2), y="14").text = direction
    ET.SubElement(g, "text", x=str((label_width + width) / 2), y="14").text = str(count)
    return ET.tostring(svg, encoding="utf-8", xml_declaration=True) + b"\n"


def render_snapshot(heads, counts, observed=None):
    if observed is None:
        observed = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%d %H:%M:%S UTC")
    assets = {FILENAME: render(heads, counts, observed)}
    names = iter(BADGE_NAMES)
    for line, row in zip(LINES, counts):
        for base, pair in zip(MIRRORS, row):
            for (direction, label, color), count in zip(DIRECTIONS, pair):
                assets[next(names)] = render_badge(line, base, direction, label, color, count)
    return assets


def unchanged(name, old, new):
    if name != FILENAME or old == new:
        return old == new
    # Only the observation time can be ignored. A new head with identical counts
    # must still refresh the recorded SHA in the summary.
    try:
        left, right = ET.fromstring(old), ET.fromstring(new)
    except ET.ParseError:
        return False
    for root in (left, right):
        stamp = root.find(".//{*}text[@id='snapshot-time']")
        if stamp is None:
            return False
        stamp.text = ""
    return ET.tostring(left) == ET.tostring(right)


def publish(assets):
    expected = {FILENAME, *BADGE_NAMES}
    if assets.keys() != expected:
        raise ValueError("incomplete README status snapshot")

    current = git("ls-remote", "--heads", "origin", STATUS_REF).split()
    parent = current[0].decode() if current else None
    if parent:
        git("fetch", "--no-tags", "--depth=1", "origin", STATUS_REF)
        if git("rev-parse", "FETCH_HEAD").decode().strip() != parent:
            raise RuntimeError("status branch advanced during fetch; keeping the remote version")
        old_files = set(git("ls-tree", "--name-only", parent).decode().splitlines())
        if old_files not in ({FILENAME}, PREVIOUS_FILES, THREE_LINE_FILES, expected):
            raise RuntimeError("status branch contains unexpected or missing files")
        if old_files == expected and all(
                unchanged(name, git("show", f"{parent}:{name}"), data)
                for name, data in assets.items()):
            return
    entries = []
    for name, data in sorted(assets.items()):
        blob = git("hash-object", "-w", "--stdin", data=data).decode().strip()
        entries.append(f"100644 blob {blob}\t{name}\n")
    tree = git("mktree", data="".join(entries).encode()).decode().strip()
    commit = git("-c", "user.name=github-actions[bot]", "-c",
                 "user.email=41898282+github-actions[bot]@users.noreply.github.com",
                 "commit-tree", tree, *(["-p", parent] if parent else []),
                 "-m", "Refresh README upstream comparison").decode().strip()
    git("push", "origin", f"{commit}:{STATUS_REF}")


if __name__ == "__main__":
    import argparse

    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("repository")
    preview = parser.add_mutually_exclusive_group()
    preview.add_argument("--output", type=Path, help="write the legacy local preview")
    preview.add_argument("--output-dir", type=Path, help="write all status SVGs as local previews")
    args = parser.parse_args()
    assets = render_snapshot(*collect(args.repository))
    if args.output:
        args.output.write_bytes(assets[FILENAME])
    elif args.output_dir:
        args.output_dir.mkdir(parents=True, exist_ok=True)
        for name, data in assets.items():
            (args.output_dir / name).write_bytes(data)
    else:
        publish(assets)
