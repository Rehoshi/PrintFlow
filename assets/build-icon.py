"""Generate the Windows icon and header artwork with Pillow."""

from pathlib import Path

from PIL import Image, ImageDraw


assets = Path(__file__).resolve().parent
icon = Image.new("RGBA", (256, 256))
draw = ImageDraw.Draw(icon)

draw.rounded_rectangle((4, 4, 251, 251), radius=54, fill="#2F62DF")
draw.rounded_rectangle((79, 44, 176, 119), radius=10, fill="#E1EBFF")
draw.rounded_rectangle((44, 87, 211, 168), radius=23, fill="#FFFFFF")
draw.rounded_rectangle((67, 139, 188, 158), radius=9, fill="#18366D")
draw.rounded_rectangle((80, 146, 175, 210), radius=9, fill="#E1EBFF")
draw.rounded_rectangle((99, 166, 157, 175), radius=4, fill="#2F62DF")
draw.rounded_rectangle((99, 183, 143, 192), radius=4, fill="#2F62DF")
draw.ellipse((168, 106, 182, 120), fill="#2F62DF")

icon.save(assets / "PrintFlow.png")
icon.save(assets / "PrintFlow.ico", sizes=[(size, size) for size in (16, 20, 24, 32, 40, 48, 64, 128, 256)])
