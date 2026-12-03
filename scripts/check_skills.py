#!/usr/bin/env python3
# Validate the expected skills, plugin manifests, matching versions, and absence
# of bundled MCP registration. Check each skill's metadata, license, JSON files,
# and local Markdown links, then repeat those checks on a temporary standalone
# copy to ensure its references are self-contained and portable.
# With --sync-versions, update dependent manifests from plugin.json first.
# This checks bundle consistency, not agent behavior or scenario outcomes.
"""Check the skills bundle, optionally synchronizing versions from plugin.json."""

import argparse
import json
import re
import shutil
import tempfile
from pathlib import Path
from urllib.parse import unquote, urlsplit


ROOT = Path(__file__).resolve().parents[1]
SKILLS = ROOT / "skills"
NAMES = {
    "fab-inspector-inspection",
    "fab-inspector-rules-creation",
    "fab-inspector-rules-discovery",
    "fab-inspector-for-agentic-dev",
    "fab-inspector-for-cicd",
}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sync_versions():
    plugin = json.loads((ROOT / "plugin.json").read_text(encoding="utf-8"))
    version = plugin["version"]
    require(isinstance(version, str) and bool(version.strip()) and
            "\n" not in version and "\r" not in version, "Invalid plugin.json version")
    updates = {}
    for relative in (".claude-plugin/plugin.json", ".github/plugin/marketplace.json",
                     ".claude-plugin/marketplace.json"):
        path = ROOT / relative
        text = path.read_text(encoding="utf-8")
        manifest = json.loads(text)
        if relative.endswith("marketplace.json"):
            entries = [entry for entry in manifest["plugins"] if entry["name"] == plugin["name"]]
            require(len(entries) == 1, f"{path}: expected exactly one {plugin['name']} entry")
            entry = entries[0]
        else:
            require(manifest["name"] == plugin["name"], f"{path}: plugin name differs")
            entry = manifest
        if entry["version"] != version:
            entry["version"] = version
            updates[path] = json.dumps(manifest, indent=2, ensure_ascii=False) + "\n"
    path = ROOT / "apm.yml"
    text = path.read_text(encoding="utf-8")
    updated, count = re.subn(r"^version:[^\n]*$", lambda match: f"version: {version}",
                             text, flags=re.MULTILINE)
    require(count == 1, f"{path}: expected exactly one top-level version field")
    if updated != text:
        updates[path] = updated
    for path, text in updates.items():
        path.write_text(text, encoding="utf-8")
        print(f"Synchronized {path.relative_to(ROOT)} to {version}")


def check_skill(skill):
    manifest = skill / "SKILL.md"
    text = manifest.read_text(encoding="utf-8")
    match = re.match(r"\A---\n(.*?)\n---\n", text, re.DOTALL)
    require(match is not None, f"{manifest}: missing YAML frontmatter")
    fields = {}
    for line in match.group(1).splitlines():
        key, separator, value = line.partition(":")
        require(separator and key not in fields, f"{manifest}: invalid metadata line {line!r}")
        fields[key] = value.strip()
    require(fields.get("name") == skill.name, f"{manifest}: name must match directory")
    require(bool(fields.get("description")), f"{manifest}: missing description")
    description = json.loads(fields["description"])
    require(isinstance(description, str) and 0 < len(description) <= 1024,
            f"{manifest}: description must be a nonempty quoted string up to 1024 characters")
    require((skill / "LICENSE.txt").is_file(), f"{skill}: missing license")

    for path in skill.rglob("*"):
        require(not path.is_symlink(), f"{path}: symlinks are not portable")
        if not path.is_file():
            continue
        if path.suffix == ".json" or path.name == ".platform":
            json.loads(path.read_text(encoding="utf-8"))
        if path.suffix != ".md":
            continue
        for link in re.findall(r"\[[^\]]+\]\(([^)]+)\)", path.read_text(encoding="utf-8")):
            url = urlsplit(link)
            if url.scheme or url.netloc or not url.path:
                continue
            target = (path.parent / unquote(url.path)).resolve()
            require(target.is_relative_to(skill.resolve()), f"{path}: reference escapes skill: {link}")
            require(target.exists(), f"{path}: missing reference: {link}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sync-versions", action="store_true",
                        help="copy the root plugin.json version to dependent manifests before checking")
    args = parser.parse_args()
    if args.sync_versions:
        sync_versions()
    actual = {path.name for path in SKILLS.iterdir() if path.is_dir()}
    require(actual == NAMES, f"Unexpected skill directories: {actual ^ NAMES}")
    plugin = json.loads((ROOT / "plugin.json").read_text(encoding="utf-8"))
    claude = json.loads((ROOT / ".claude-plugin/plugin.json").read_text(encoding="utf-8"))
    require(plugin["name"] == claude["name"] == "fab-inspector-skills", "Plugin names differ")
    version_hint = "Run python scripts/check_skills.py --sync-versions after updating root plugin.json."
    require(plugin["version"] == claude["version"], f"Plugin versions differ. {version_hint}")
    require("mcpServers" not in plugin and "mcpServers" not in claude, "Plugin declares MCP")
    for path in (ROOT / ".github/plugin/marketplace.json", ROOT / ".claude-plugin/marketplace.json"):
        marketplace = json.loads(path.read_text(encoding="utf-8"))
        entry = marketplace["plugins"][0]
        require("mcpServers" not in entry, f"{path}: marketplace declares MCP")
        require(marketplace["name"] == "fab-inspector-collection", f"{path}: marketplace name differs")
        require(entry["name"] == plugin["name"] and entry["version"] == plugin["version"],
                f"{path}: plugin name or version differs. {version_hint}")
        require((ROOT / entry["source"]).resolve() == ROOT, f"{path}: source is not plugin root")
    apm = (ROOT / "apm.yml").read_text(encoding="utf-8")
    require(f"name: {plugin['name']}\n" in apm and f"version: {plugin['version']}\n" in apm,
            f"APM name or version differs. {version_hint}")
    require(f"description: {plugin['description']}\n" in apm, "APM description differs")
    require(not re.search(r"^\s*(mcp|mcpServers):", apm, re.MULTILINE), "APM declares MCP")
    require(not any((ROOT / path).exists() for path in ("mcp.json", ".mcp.json")),
            "Plugin unexpectedly registers MCP")
    for skill in sorted(SKILLS.iterdir()):
        if skill.is_dir():
            check_skill(skill)
            with tempfile.TemporaryDirectory() as temporary:
                installed = Path(temporary) / skill.name
                shutil.copytree(skill, installed)
                check_skill(installed)
    print("Skills, manifests, examples and copied references are consistent.")


if __name__ == "__main__":
    main()
