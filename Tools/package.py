"""Assemble a Windows portfolio release from a fresh CompactBuild.Windows output."""
from pathlib import Path
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]
PLAYER = ROOT / "Player"


def portable_assembly(data):
    # Roslyn writes the full machine-specific PDB path after CodeView's RSDS
    # header (signature, 16-byte ID, 4-byte age). Keep the filename and GUID.
    # Only touch our project's unsigned Mono assembly in the ZIP copy.
    name = b"Assembly-CSharp.pdb"
    marker = re.compile(rb"RSDS.{20}((?:[a-zA-Z]:[\\/]|[\\/])[^\0]*[\\/]" +
                        re.escape(name) + rb")\0", re.S | re.I)
    def clean(match):
        return match[0][:24] + name.ljust(len(match[1]), b"\0") + b"\0"
    result = marker.sub(clean, data)
    if len(data) != len(result) or any(str(ROOT).replace("\\", sep).encode("utf8") in result
                                       for sep in ("/", "\\")):
        raise ValueError("Check project path in Assembly-CSharp.dll")
    return result


def main():
    out = ROOT / "Dist" / "Yunting-Studio-Windows-x64.zip"
    out.parent.mkdir(exist_ok=True)
    required = ("Yunting.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe",
                "Yunting_Data/Managed/Assembly-CSharp.dll",
                "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll")
    files = [PLAYER / f for f in required[:3]]
    for directory in ("Yunting_Data", "MonoBleedingEdge"):
        files.extend(p for p in (PLAYER / directory).rglob("*") if p.is_file())
    if any(not (PLAYER / f).is_file() for f in required):
        raise FileNotFoundError("Build the Windows player first")
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        z.write(ROOT / "Docs/QuickStart.txt", "先看这里.txt")
        z.write(ROOT / "THIRD_PARTY.md", "THIRD_PARTY.md")
        for path in sorted(files):
            key = path.relative_to(PLAYER).as_posix()
            if path.suffix.lower() in (".pdb", ".mdb", ".log", ".bak", ".tmp"):
                raise ValueError("Unexpected development file " + key)
            if key.startswith("Yunting_Data/StreamingAssets/"):
                expected = ROOT / "Assets/StreamingAssets" / path.name
                if path.suffix != ".yt" or path.read_bytes() != expected.read_bytes():
                    raise ValueError("Unexpected or outdated scene asset " + key)
            if key == required[3]:
                z.writestr(key, portable_assembly(path.read_bytes()))
            else:
                z.write(path, key)
    with zipfile.ZipFile(out) as z:
        bad = z.testzip()
        if bad:
            raise RuntimeError("CRC failed for " + bad)
    print(out.name, out.stat().st_size, "bytes")


if __name__ == "__main__":
    main()
