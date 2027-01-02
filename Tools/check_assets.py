"""Pre-merge asset and source checks. Runs offline, without Unity or credentials."""
from pathlib import Path
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
ASSETS = Path("Game/Assets")
GUID = re.compile(rb"^guid: ([0-9a-fA-F]{32})\s*$", re.MULTILINE)
MARKER = re.compile(rb"^(<<<<<<< |=======\r?$|>>>>>>> )", re.MULTILINE)


def check(files):
    seen = {}
    errors = []
    directories = {parent for f in files for parent in f.parents}
    for path in sorted(files | directories):
        asset = ASSETS in path.parents
        if asset and path.suffix != ".meta" and Path(str(path) + ".meta") not in files:
            errors.append(f"Missing Unity metadata for {path}")
        if path not in files:
            continue
        if path.suffix not in {".cs", ".shader", ".meta", ".md", ".unity", ".asset",
                               ".prefab", ".yml", ".json", ".ps1", ".py", ".mat"}:
            continue
        data = (ROOT / path).read_bytes()
        if MARKER.search(data):
            errors.append(f"Unresolved merge marker in {path}")
        if asset and path.suffix == ".meta":
            source = path.with_suffix("")
            if source not in files and source not in directories:
                errors.append(f"Missing source for {path}")
            match = GUID.search(data)
            if not match:
                errors.append(f"Missing or malformed Unity GUID in {path}")
                continue
            key = match[1].lower()
            if key in seen:
                errors.append(f"Duplicate Unity GUID in {path} and {seen[key]}")
            seen[key] = path
    return errors


if __name__ == "__main__":
    paths = subprocess.check_output(["git", "ls-files", "-z"], cwd=ROOT)
    files = {Path(p) for p in paths.decode("utf-8").split("\0") if p}
    problems = check(files)
    for message in problems:
        print(message)
    print(f"Checked {len(files)} tracked paths, {len(problems)} problems")
    sys.exit(bool(problems))
