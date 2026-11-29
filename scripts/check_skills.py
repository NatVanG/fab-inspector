#!/usr/bin/env python3
"""Check the skills bundle and its self-contained resources."""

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
    "fab-inspector-for-agentic-dev",
}


def require(condition, message):
    if not condition:
        raise ValueError(message)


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
    actual = {path.name for path in SKILLS.iterdir() if path.is_dir()}
    require(actual == NAMES, f"Unexpected skill directories: {actual ^ NAMES}")
    plugin = json.loads((ROOT / "plugin.json").read_text(encoding="utf-8"))
    claude = json.loads((ROOT / ".claude-plugin/plugin.json").read_text(encoding="utf-8"))
    require(plugin["name"] == claude["name"] == "fab-inspector-skills", "Plugin names differ")
    require(plugin["version"] == claude["version"], "Plugin versions differ")
    require("mcpServers" not in plugin and "mcpServers" not in claude, "Plugin declares MCP")
    for path in (ROOT / ".github/plugin/marketplace.json", ROOT / ".claude-plugin/marketplace.json"):
        marketplace = json.loads(path.read_text(encoding="utf-8"))
        entry = marketplace["plugins"][0]
        require("mcpServers" not in entry, f"{path}: marketplace declares MCP")
        require(marketplace["name"] == "fab-inspector-collection", f"{path}: marketplace name differs")
        require(entry["name"] == plugin["name"] and entry["version"] == plugin["version"],
                f"{path}: plugin name or version differs")
        require((ROOT / entry["source"]).resolve() == ROOT, f"{path}: source is not plugin root")
    apm = (ROOT / "apm.yml").read_text(encoding="utf-8")
    require(f"name: {plugin['name']}\n" in apm and f"version: {plugin['version']}\n" in apm,
            "APM name or version differs")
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
