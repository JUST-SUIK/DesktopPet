"""
Ordis SVG → Animated GIF converter
Usage: python svg_to_gif.py
Output: ordis_idle.gif (seamless 6s loop) + ordis_talking.gif (voice mode)

Renderer: auto-detects resvg.exe in script dir, falls back to svglib.
For best quality, download resvg from https://github.com/RazrFalcon/resvg/releases
and place resvg.exe next to this script.

Dependencies: pip install Pillow svglib reportlab (and optionally resvg.exe)
"""

import math
import io
import os
import re
import subprocess
import shutil
import sys
from xml.etree import ElementTree as ET

from PIL import Image

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
SVG_PATH = os.path.join(SCRIPT_DIR, "ordis_idle.svg")

# --- Config ---
FPS = 20
DURATION = 6.0  # seconds, all animation periods divide this evenly
FRAME_COUNT = int(FPS * DURATION)
FRAME_MS = int(1000 / FPS)
SIZE = 200

# Period choices (all divide 6 evenly): 1s, 1.5s, 2s, 3s, 6s

# --- Detect renderer ---
RENDERER = None
RESVG_PATH = None

def _detect_renderer():
    global RENDERER, RESVG_PATH
    candidates = [
        os.path.join(SCRIPT_DIR, "resvg.exe"),
        shutil.which("resvg") or "",
    ]
    for p in candidates:
        if p and os.path.exists(p) and os.access(p, os.X_OK):
            RENDERER = "resvg"
            RESVG_PATH = p
            return
    try:
        from reportlab.lib.utils import rl_config
        rl_config.renderPMBackend = 'PIL'  # force Pillow, avoid Cairo DLL dependency
        from svglib.svglib import svg2rlg
        from reportlab.graphics import renderPM
        RENDERER = "svglib"
    except ImportError:
        pass

_detect_renderer()

if RENDERER is None:
    print("ERROR: No renderer found. Install svglib: pip install svglib reportlab")
    print("   Or get resvg: https://github.com/RazrFalcon/resvg/releases")
    sys.exit(1)

print(f"Renderer: {RENDERER}" + (f" ({RESVG_PATH})" if RESVG_PATH else ""))


# --- svglib preprocessor (gradient/filter fallback) ---
_GRADIENT_FALLBACKS = {
    "url(#coreGlow)": "#0a1e3d",
    "url(#eyeGlow)": "#00aaff",
    "url(#cubeFaceTop)": "#1a3a5c",
    "url(#cubeFaceLeft)": "#0a1628",
    "url(#cubeFaceRight)": "#112744",
}

def _preprocess_for_svglib(svg_str):
    for pattern, fallback in _GRADIENT_FALLBACKS.items():
        svg_str = svg_str.replace(pattern, fallback)
    svg_str = re.sub(r'\s+filter="url\(#[^)]+\)"', "", svg_str)
    return svg_str


# --- Animation model ---

# Each element defined by: id, animation type, params
# Types: "orbit" (circular path), "float" (vertical bounce), "pulse" (opacity)

ORBIT_ELEMENTS = [
    # Orbit 1: r=60, period=3s, 3 frags at 120° spacing
    {"id": "orbit_1_0", "radius": 60, "period": 3.0, "phase": 0},
    {"id": "orbit_1_1", "radius": 60, "period": 3.0, "phase": 2.094},
    {"id": "orbit_1_2", "radius": 60, "period": 3.0, "phase": 4.189},
    # Orbit 2: r=75, period=6s, 3 frags
    {"id": "orbit_2_0", "radius": 75, "period": 6.0, "phase": 0},
    {"id": "orbit_2_1", "radius": 75, "period": 6.0, "phase": 1.571},
    {"id": "orbit_2_2", "radius": 75, "period": 6.0, "phase": 3.665},
    # Orbit 3: r=88, period=6s, 2 frags
    {"id": "orbit_3_0", "radius": 88, "period": 6.0, "phase": 0.524},
    {"id": "orbit_3_1", "radius": 88, "period": 6.0, "phase": 3.665},
]

FLOAT_ELEMENTS = [
    # (base_x, base_y) are the original center positions in the SVG
    # float_0 and float_1 orbit around center (100,100) + vertical bounce
    {"id": "float_0", "base_x": 157, "base_y": 30, "period": 1.5, "amplitude": 3.5,
     "orbit_radius": 90.27, "orbit_period": 6.0, "orbit_phase": -0.886},
    {"id": "float_1", "base_x": 41, "base_y": 22, "period": 2.0, "amplitude": 3.0,
     "orbit_radius": 97.80, "orbit_period": 6.0, "orbit_phase": -2.218},
    # float_2 stays in place (vertical bounce only, no orbit)
    {"id": "float_2", "base_x": 35, "base_y": 131, "period": 3.0, "amplitude": 2.5},
]

PULSE_ELEMENTS = [
    {"id": "particle_0", "period": 1.0, "base_opacity": 0.5, "swing": 0.25},
    {"id": "particle_1", "period": 1.5, "base_opacity": 0.25, "swing": 0.2},
    {"id": "particle_2", "period": 2.0, "base_opacity": 0.45, "swing": 0.25},
]

# Core pulse rings (subtle in idle)
CORE_PULSE_ELEMENTS = [
    {"id": "core_pulse_1", "period": 1.5, "base_opacity": 0.25, "swing": 0.0},
    {"id": "core_pulse_2", "period": 1.5, "base_opacity": 0.12, "swing": 0.0},
]

# Core talking elements (brightness expands from idle, size grows with voice)
# id, idle_opacity, idle_radius
CORE_TALK_ELEMENTS = [
    {"id": "core_mid", "idle_opacity": 0.95, "idle_radius": 6},
    {"id": "core_bright", "idle_opacity": 0.9, "idle_radius": 3},
    {"id": "core_pulse_1", "idle_opacity": 0.25, "idle_radius": 15},
    {"id": "core_pulse_2", "idle_opacity": 0.12, "idle_radius": 20},
]

# Energy ray elements for talking pulse
ENERGY_RAY_IDS = [
    "ray_n", "ray_s", "ray_w", "ray_e",
    "ray_nw", "ray_ne", "ray_sw", "ray_se",
]


# --- Voice amplitude simulator (for talking mode) ---
def voice_amp(t):
    """Simulated speech envelope: irregular bursts ~3-5 Hz syllable rate."""
    a = (math.sin(t * 3.7) + 1) * 0.5   # syllable rhythm
    b = (math.sin(t * 8.1) + 1) * 0.15  # high freq detail
    c = (math.sin(t * 1.3) + 1) * 0.35  # phrase envelope
    amp = min(1.0, a * 0.5 + b + c * 0.3)
    # Add dead zones (brief pauses between phrases)
    envelope = (math.sin(t * 0.7) + 1) * 0.5
    return amp * envelope


def render_frame(t, mode="idle"):
    """Render a single frame as PIL Image at time t seconds."""
    tree = ET.parse(SVG_PATH)
    root = tree.getroot()

    talk = voice_amp(t) if mode == "talking" else 0.0
    center_x, center_y = 100, 100

    # --- Orbit fragments ---
    for el in ORBIT_ELEMENTS:
        elem = root.find(f'.//*[@id="{el["id"]}"]')
        if elem is None:
            continue
        angle = 2 * math.pi * t / el["period"] + el["phase"]
        r = el["radius"]
        # Talking: strong radial pulse (inward/outward) synced to voice
        if mode == "talking":
            pulse = math.sin(t * 7.0 + el["phase"]) * talk * 9.0
            r += pulse
        x = center_x + r * math.cos(angle)
        y = center_y + r * math.sin(angle)
        elem.set("transform", f"translate({x:.1f}, {y:.1f})")

    # --- Floating fragments (large pieces): orbit + vertical bounce ---
    for el in FLOAT_ELEMENTS:
        elem = root.find(f'.//*[@id="{el["id"]}"]')
        if elem is None:
            continue

        # Vertical bounce
        bounce = math.sin(2 * math.pi * t / el["period"]) * el["amplitude"]

        # Orbit position (for fragments with orbit parameters)
        if "orbit_radius" in el:
            angle = 2 * math.pi * t / el["orbit_period"] + el["orbit_phase"]
            r = el["orbit_radius"]
            if mode == "talking":
                radial_pulse = math.sin(t * 7.0 + el["orbit_phase"]) * talk * 5.0
                r += radial_pulse
            orbit_x = center_x + r * math.cos(angle)
            orbit_y = center_y + r * math.sin(angle)
        else:
            orbit_x = el["base_x"]
            orbit_y = el["base_y"]

        # Offset from SVG native position to desired orbit position + bounce
        x_off = orbit_x - el["base_x"]
        y_off = orbit_y - el["base_y"] + bounce

        # Talking: voice shake on top
        if mode == "talking":
            y_off += math.sin(t * 14.0 + el["base_y"] * 0.1) * talk * 2.5
            x_off += math.cos(t * 11.0 + el["base_x"] * 0.1) * talk * 1.5

        elem.set("transform", f"translate({x_off:.1f}, {y_off:.1f})")

    # --- Pulse particles ---
    for el in PULSE_ELEMENTS:
        elem = root.find(f'.//*[@id="{el["id"]}"]')
        if elem is None:
            continue
        op = el["base_opacity"] + math.sin(2 * math.pi * t / el["period"]) * el["swing"]
        if talk > 0.1:
            op += talk * 0.2
        op = max(0, min(1, op))
        elem.set("opacity", f"{op:.2f}")

    # --- Core pulse (subtle in idle, stronger in talking) ---
    for el in CORE_PULSE_ELEMENTS:
        elem = root.find(f'.//*[@id="{el["id"]}"]')
        if elem is None:
            continue
        swing = el["swing"] + talk * 0.2
        op = el["base_opacity"] + math.sin(2 * math.pi * t / el["period"]) * swing
        op = max(0.05, min(1, op))
        elem.set("opacity", f"{op:.2f}")

    # Talking: core expands and brightens from idle levels (never drops below idle)
    if mode == "talking":
        # Core inner: size expansion is the primary talking indicator
        core_inner = root.find('.//*[@id="core_inner"]')
        if core_inner is not None:
            r = 10 + talk * 5
            core_inner.set("r", f"{r:.1f}")
            # opacity stays at/above idle (idle is from gradient, don't lower it)
            core_inner.set("opacity", f"{0.85 + talk * 0.15:.2f}")

        # Core rings: size grows, opacity rises from idle base
        for el in CORE_TALK_ELEMENTS:
            elem = root.find(f'.//*[@id="{el["id"]}"]')
            if elem is not None:
                r = el["idle_radius"] + talk * 5
                elem.set("r", f"{r:.1f}")
                # Opacity: idle base + voice boost (never below idle)
                op = el["idle_opacity"] + talk * 0.5
                op = min(1.0, op)
                elem.set("opacity", f"{op:.2f}")

        # Energy rays: brighter with voice
        for ray_id in ENERGY_RAY_IDS:
            elem = root.find(f'.//*[@id="{ray_id}"]')
            if elem is not None:
                idle_op = float(elem.get("opacity", "0.4"))
                op = idle_op + talk * 0.4
                op = min(1.0, op)
                elem.set("opacity", f"{op:.2f}")

    svg_str = ET.tostring(root, encoding="unicode")

    # Render
    if RENDERER == "resvg":
        proc = subprocess.run(
            [RESVG_PATH, "-", "-c"],
            input=svg_str.encode("utf-8"),
            capture_output=True,
        )
        if proc.returncode != 0:
            raise RuntimeError(f"resvg failed: {proc.stderr.decode()}")
        return Image.open(io.BytesIO(proc.stdout))
    else:
        from reportlab.lib.utils import rl_config
        rl_config.renderPMBackend = 'PIL'
        from svglib.svglib import svg2rlg
        from reportlab.graphics import renderPM
        svg_str = _preprocess_for_svglib(svg_str)
        drawing = svg2rlg(io.StringIO(svg_str))
        if drawing is None:
            raise RuntimeError(f"svglib failed at t={t:.2f}s")
        scale = SIZE / drawing.width
        drawing.scale(scale, scale)
        drawing.width = drawing.height = SIZE
        png = renderPM.drawToString(drawing, fmt="PNG")
        return Image.open(io.BytesIO(png))


def generate_gif(output_path, mode="idle"):
    """Generate animated GIF for given mode."""
    label = "Idle" if mode == "idle" else "Talking"
    print(f"\nGenerating {label} GIF: {output_path}")
    print(f"  {FRAME_COUNT} frames @ {FPS}fps, {DURATION}s loop")

    frames = []
    for i in range(FRAME_COUNT):
        t = i / FPS
        frame = render_frame(t, mode)

        # Keep RGBA transparency for GIF (transparent bg, opaque content)
        if frame.mode == "RGBA":
            alpha = frame.getchannel("A")
            # Composite onto white for correct color rendering, then quantize
            bg = Image.new("RGBA", frame.size, (255, 255, 255, 255))
            rgb = Image.alpha_composite(bg, frame).convert("RGB")
            frame = rgb.quantize(colors=255, method=Image.Quantize.MEDIANCUT)
            # Make palette index 0 transparent where alpha < 128
            # paste(0, mask): where mask==255, set pixel to palette index 0
            transp_mask = alpha.point(lambda a: 255 if a < 128 else 0)
            frame.paste(0, transp_mask)
        elif frame.mode == "RGB":
            frame = frame.convert("P", palette=Image.Palette.ADAPTIVE)
        else:
            frame = frame.convert("P", palette=Image.Palette.ADAPTIVE)

        frames.append(frame)

        if (i + 1) % 30 == 0 or i == 0:
            print(f"  Frame {i + 1}/{FRAME_COUNT} (t={t:.1f}s)")

    frames[0].save(
        output_path,
        save_all=True,
        append_images=frames[1:],
        duration=FRAME_MS,
        loop=0,
        transparency=0,
        disposal=2,
        optimize=True,
    )

    size_kb = os.path.getsize(output_path) / 1024
    print(f"  Done: {size_kb:.0f} KB, infinite loop")


def main():
    if not os.path.exists(SVG_PATH):
        print(f"ERROR: {SVG_PATH} not found")
        sys.exit(1)

    generate_gif(os.path.join(SCRIPT_DIR, "ordis_idle.gif"), "idle")
    generate_gif(os.path.join(SCRIPT_DIR, "ordis_talking.gif"), "talking")

    print("\nAll done. Output files:")
    print(f"  {os.path.join(SCRIPT_DIR, 'ordis_idle.gif')}")
    print(f"  {os.path.join(SCRIPT_DIR, 'ordis_talking.gif')}")


if __name__ == "__main__":
    main()
