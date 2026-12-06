"""
Cross-platform release & installer packager for Sim Ndeso (Syubadubin Studios).
Publishes self-contained .NET 10 binaries for win-x64, linux-x64, osx-arm64, osx-x64
and packages native platform installers:
  - Windows x64 : Inno Setup 6 installer (.exe) + portable (.zip)
  - Linux x64   : Debian/Ubuntu package (.deb) + universal installer (.tar.gz with install.sh)
  - macOS arm64 : Sim Ndeso.app bundle + Install Sim Ndeso.command (.tar.gz)
  - macOS x64   : Sim Ndeso.app bundle + Install Sim Ndeso.command (.tar.gz)
  - Checksums   : SHA256SUMS.txt
"""
import hashlib
import io
import os
import shutil
import struct
import subprocess
import sys
import tarfile
import time
import zipfile
from pathlib import Path
from PIL import Image

VERSION = "1.1.0"
ROOT = Path(__file__).resolve().parent.parent
CSPROJ = ROOT / "src" / "SimNdeso.Desktop" / "SimNdeso.Desktop.csproj"
PUBLISH_ROOT = ROOT / "publish"
DIST_DIR = ROOT / "dist"
ICON_PNG = ROOT / "src" / "SimNdeso.Desktop" / "Assets" / "simndeso-icon.png"
ISS_FILE = ROOT / "packaging" / "windows" / "SimNdeso.iss"

def run(cmd, cwd=ROOT):
    print(f"> {' '.join(str(c) for c in cmd)}")
    res = subprocess.run(cmd, cwd=cwd)
    if res.returncode != 0:
        sys.exit(res.returncode)

def dotnet_publish(rid: str) -> Path:
    out_dir = PUBLISH_ROOT / rid
    if out_dir.exists():
        shutil.rmtree(out_dir)
    run([
        "dotnet", "publish", str(CSPROJ),
        "-c", "Release",
        "-r", rid,
        "--self-contained", "true",
        "-p:PublishSingleFile=true",
        "-p:IncludeNativeLibrariesForSelfExtract=true",
        "-p:DebugType=None",
        "-p:DebugSymbols=false",
        "-o", str(out_dir),
    ])
    return out_dir

def make_zip(src_dir: Path, dst_zip: Path, top_folder: str):
    with zipfile.ZipFile(dst_zip, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        for p in sorted(src_dir.rglob("*")):
            if p.is_file():
                arc = f"{top_folder}/{p.relative_to(src_dir).as_posix()}"
                zf.write(p, arc)
    print(f"Created {dst_zip.name} ({dst_zip.stat().st_size / 1_048_576:.1f} MB)")

def build_windows_installers(win_dir: Path):
    # 1. Portable ZIP
    make_zip(win_dir, DIST_DIR / f"SimNdeso-{VERSION}-win-x64-portable.zip", f"SimNdeso-{VERSION}-win-x64")

    # 2. Native Inno Setup 6 Installer (.exe)
    iscc_candidates = [
        Path(os.environ.get("LOCALAPPDATA", "")) / "Programs" / "Inno Setup 6" / "ISCC.exe",
        Path(r"C:\Program Files (x86)\Inno Setup 6\ISCC.exe"),
        Path(r"C:\Program Files\Inno Setup 6\ISCC.exe"),
    ]
    iscc = next((p for p in iscc_candidates if p.exists()), None)
    if iscc is None:
        raise RuntimeError("Inno Setup 6 ISCC.exe not found!")
    run([str(iscc), str(ISS_FILE)])

def add_tar_bytes(tf: tarfile.TarFile, arcname: str, data: bytes, mode: int = 0o644):
    ti = tarfile.TarInfo(name=arcname)
    ti.size = len(data)
    ti.mode = mode
    ti.mtime = int(time.time())
    ti.uname = "root"
    ti.gname = "root"
    tf.addfile(ti, io.BytesIO(data))

def add_tar_file(tf: tarfile.TarFile, src: Path, arcname: str, mode: int = 0o644):
    data = src.read_bytes()
    add_tar_bytes(tf, arcname, data, mode=mode)

def ar_member(name: str, data: bytes) -> bytes:
    header = (
        f"{name:<16}"
        f"{int(time.time()):<12}"
        f"{'0':<6}"
        f"{'0':<6}"
        f"{'100644':<8}"
        f"{len(data):<10}"
        "`\n"
    ).encode("ascii")
    assert len(header) == 60
    pad = b"\n" if len(data) % 2 == 1 else b""
    return header + data + pad

def build_linux_installers(linux_dir: Path):
    desktop_entry = (
        "[Desktop Entry]\n"
        "Type=Application\n"
        "Name=Sim Ndeso\n"
        "GenericName=Indonesian Village City Builder\n"
        "Comment=2D Isometric Indonesian Village City Builder by Syubadubin Studios\n"
        "Exec=/usr/bin/sim-ndeso\n"
        "Icon=sim-ndeso\n"
        "Terminal=false\n"
        "Categories=Game;Simulation;StrategyGame;\n"
        "Keywords=simcity;village;ndeso;indonesia;builder;\n"
    ).encode("utf-8")

    launcher_sh = (
        "#!/usr/bin/env bash\n"
        "set -e\n"
        "exec /opt/sim-ndeso/SimNdeso.Desktop \"$@\"\n"
    ).encode("utf-8")

    # 1. Genuine Debian/Ubuntu .deb package
    data_buf = io.BytesIO()
    installed_bytes = 0
    with tarfile.open(fileobj=data_buf, mode="w:gz", format=tarfile.GNU_FORMAT) as dtar:
        for p in sorted(linux_dir.rglob("*")):
            if not p.is_file():
                continue
            rel = p.relative_to(linux_dir).as_posix()
            is_exec = p.name == "SimNdeso.Desktop" or p.suffix == ".so"
            add_tar_file(dtar, p, f"./opt/sim-ndeso/{rel}", mode=0o755 if is_exec else 0o644)
            installed_bytes += p.stat().st_size

        add_tar_bytes(dtar, "./usr/bin/sim-ndeso", launcher_sh, mode=0o755)
        add_tar_bytes(dtar, "./usr/share/applications/sim-ndeso.desktop", desktop_entry, mode=0o644)
        add_tar_file(dtar, ICON_PNG, "./usr/share/icons/hicolor/256x256/apps/sim-ndeso.png", mode=0o644)

    control_txt = (
        f"Package: sim-ndeso\n"
        f"Version: {VERSION}\n"
        f"Section: games\n"
        f"Priority: optional\n"
        f"Architecture: amd64\n"
        f"Installed-Size: {max(1, installed_bytes // 1024)}\n"
        f"Maintainer: Ariana Mischa Fadhila <syubadubin@studios.local>\n"
        f"Homepage: https://github.com/SyubadubinStudios/Sim.Ndeso\n"
        f"Description: 2D Isometric Indonesian Village City Builder\n"
        f" Build and manage a Nusantara village with dynamic economy, RT/RW politics,\n"
        f" Pilkades elections, cultural festivals, WhatsApp gossip, and RW 04 folklore.\n"
        f" Created by Ariana Mischa Fadhila from Syubadubin Studios.\n"
    ).encode("utf-8")

    ctrl_buf = io.BytesIO()
    with tarfile.open(fileobj=ctrl_buf, mode="w:gz", format=tarfile.GNU_FORMAT) as ctar:
        add_tar_bytes(ctar, "./control", control_txt, mode=0o644)

    deb_path = DIST_DIR / f"sim-ndeso_{VERSION}_amd64.deb"
    with open(deb_path, "wb") as f:
        f.write(b"!<arch>\n")
        f.write(ar_member("debian-binary", b"2.0\n"))
        f.write(ar_member("control.tar.gz", ctrl_buf.getvalue()))
        f.write(ar_member("data.tar.gz", data_buf.getvalue()))
    print(f"Created {deb_path.name} ({deb_path.stat().st_size / 1_048_576:.1f} MB)")

    # 2. Universal Linux tarball with install.sh & uninstall.sh
    install_sh = (
        "#!/usr/bin/env bash\n"
        "set -e\n"
        "SCRIPT_DIR=\"$(cd \"$(dirname \"$0\")\" && pwd)\"\n"
        "APP_DIR=\"$HOME/.local/share/sim-ndeso\"\n"
        "BIN_DIR=\"$HOME/.local/bin\"\n"
        "mkdir -p \"$APP_DIR\" \"$BIN_DIR\" \"$HOME/.local/share/applications\" \"$HOME/.local/share/icons/hicolor/256x256/apps\"\n"
        "cp -r \"$SCRIPT_DIR/app/\"* \"$APP_DIR/\"\n"
        "chmod +x \"$APP_DIR/SimNdeso.Desktop\"\n"
        "ln -sf \"$APP_DIR/SimNdeso.Desktop\" \"$BIN_DIR/sim-ndeso\"\n"
        "cp \"$SCRIPT_DIR/sim-ndeso.png\" \"$HOME/.local/share/icons/hicolor/256x256/apps/sim-ndeso.png\"\n"
        "cat > \"$HOME/.local/share/applications/sim-ndeso.desktop\" <<EOF\n"
        "[Desktop Entry]\n"
        "Type=Application\n"
        "Name=Sim Ndeso\n"
        "Comment=Indonesian 2D Isometric Village City Builder (Syubadubin Studios)\n"
        "Exec=$APP_DIR/SimNdeso.Desktop\n"
        "Icon=sim-ndeso\n"
        "Terminal=false\n"
        "Categories=Game;Simulation;\n"
        "EOF\n"
        "echo \"Sim Ndeso installed! Run 'sim-ndeso' or open 'Sim Ndeso' from your app launcher.\"\n"
    ).encode("utf-8")

    uninstall_sh = (
        "#!/usr/bin/env bash\n"
        "rm -rf \"$HOME/.local/share/sim-ndeso\" \"$HOME/.local/bin/sim-ndeso\" \"$HOME/.local/share/applications/sim-ndeso.desktop\" \"$HOME/.local/share/icons/hicolor/256x256/apps/sim-ndeso.png\"\n"
        "echo \"Sim Ndeso uninstalled.\"\n"
    ).encode("utf-8")

    tar_path = DIST_DIR / f"SimNdeso-{VERSION}-linux-x64.tar.gz"
    top = f"SimNdeso-{VERSION}-linux-x64"
    with tarfile.open(tar_path, "w:gz", format=tarfile.GNU_FORMAT) as tf:
        for p in sorted(linux_dir.rglob("*")):
            if p.is_file():
                rel = p.relative_to(linux_dir).as_posix()
                is_exec = p.name == "SimNdeso.Desktop" or p.suffix == ".so"
                add_tar_file(tf, p, f"{top}/app/{rel}", mode=0o755 if is_exec else 0o644)
        add_tar_file(tf, ICON_PNG, f"{top}/sim-ndeso.png", mode=0o644)
        add_tar_bytes(tf, f"{top}/install.sh", install_sh, mode=0o755)
        add_tar_bytes(tf, f"{top}/uninstall.sh", uninstall_sh, mode=0o755)
    print(f"Created {tar_path.name} ({tar_path.stat().st_size / 1_048_576:.1f} MB)")

def create_icns_bytes(png_path: Path) -> bytes:
    """Packs a valid macOS .icns icon containing PNG-encoded ic07 (128), ic08 (256), ic09 (512)."""
    base = Image.open(png_path).convert("RGBA")
    chunks = bytearray()
    for tag, sz in [(b"ic07", 128), (b"ic08", 256), (b"ic09", 512)]:
        buf = io.BytesIO()
        base.resize((sz, sz), Image.Resampling.LANCZOS).save(buf, format="PNG")
        data = buf.getvalue()
        chunks += tag + struct.pack(">I", len(data) + 8) + data
    return b"icns" + struct.pack(">I", len(chunks) + 8) + bytes(chunks)

def build_macos_bundle(osx_dir: Path, arch_label: str):
    icns_bytes = create_icns_bytes(ICON_PNG)
    info_plist = (
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n"
        "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n"
        "<plist version=\"1.0\">\n"
        "<dict>\n"
        "  <key>CFBundleName</key><string>Sim Ndeso</string>\n"
        "  <key>CFBundleDisplayName</key><string>Sim Ndeso</string>\n"
        "  <key>CFBundleIdentifier</key><string>com.syubadubinstudios.simndeso</string>\n"
        f"  <key>CFBundleVersion</key><string>{VERSION}</string>\n"
        f"  <key>CFBundleShortVersionString</key><string>{VERSION}</string>\n"
        "  <key>CFBundlePackageType</key><string>APPL</string>\n"
        "  <key>CFBundleExecutable</key><string>SimNdeso.Desktop</string>\n"
        "  <key>CFBundleIconFile</key><string>simndeso.icns</string>\n"
        "  <key>LSMinimumSystemVersion</key><string>12.0</string>\n"
        "  <key>NSHighResolutionCapable</key><true/>\n"
        "</dict>\n"
        "</plist>\n"
    ).encode("utf-8")

    install_cmd = (
        "#!/usr/bin/env bash\n"
        "set -e\n"
        "DIR=\"$(cd \"$(dirname \"$0\")\" && pwd)\"\n"
        "echo \"Installing Sim Ndeso to /Applications...\"\n"
        "rm -rf \"/Applications/Sim Ndeso.app\"\n"
        "cp -R \"$DIR/Sim Ndeso.app\" \"/Applications/Sim Ndeso.app\"\n"
        "xattr -dr com.apple.quarantine \"/Applications/Sim Ndeso.app\" 2>/dev/null || true\n"
        "echo \"Done! Launching Sim Ndeso...\"\n"
        "open \"/Applications/Sim Ndeso.app\"\n"
    ).encode("utf-8")

    tar_path = DIST_DIR / f"SimNdeso-{VERSION}-{arch_label}.tar.gz"
    top = f"SimNdeso-{VERSION}-{arch_label}"
    with tarfile.open(tar_path, "w:gz", format=tarfile.GNU_FORMAT) as tf:
        add_tar_bytes(tf, f"{top}/Sim Ndeso.app/Contents/Info.plist", info_plist, mode=0o644)
        add_tar_bytes(tf, f"{top}/Sim Ndeso.app/Contents/Resources/simndeso.icns", icns_bytes, mode=0o644)
        for p in sorted(osx_dir.rglob("*")):
            if p.is_file():
                rel = p.relative_to(osx_dir).as_posix()
                is_exec = p.name == "SimNdeso.Desktop" or p.suffix == ".dylib"
                add_tar_file(tf, p, f"{top}/Sim Ndeso.app/Contents/MacOS/{rel}", mode=0o755 if is_exec else 0o644)
        add_tar_bytes(tf, f"{top}/Install Sim Ndeso.command", install_cmd, mode=0o755)
    print(f"Created {tar_path.name} ({tar_path.stat().st_size / 1_048_576:.1f} MB)")

def write_checksums():
    lines = []
    for p in sorted(DIST_DIR.iterdir()):
        if p.is_file() and p.name != "SHA256SUMS.txt":
            h = hashlib.sha256(p.read_bytes()).hexdigest()
            lines.append(f"{h}  {p.name}")
    (DIST_DIR / "SHA256SUMS.txt").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print("Wrote SHA256SUMS.txt")

def main():
    DIST_DIR.mkdir(parents=True, exist_ok=True)
    for old in DIST_DIR.iterdir():
        if old.is_file():
            old.unlink()

    win_dir = dotnet_publish("win-x64")
    linux_dir = dotnet_publish("linux-x64")
    osx_arm = dotnet_publish("osx-arm64")
    osx_x64 = dotnet_publish("osx-x64")

    build_windows_installers(win_dir)
    build_linux_installers(linux_dir)
    build_macos_bundle(osx_arm, "osx-arm64")
    build_macos_bundle(osx_x64, "osx-x64")
    write_checksums()
    print("\nALL PLATFORM INSTALLERS BUILT SUCCESSFULLY!")

if __name__ == "__main__":
    main()
