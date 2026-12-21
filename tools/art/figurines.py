"""The figurines: hand-drawn grids, one letter per pixel, looking right (docs/art/style.md).

Each letter is a colour; most materials have three tones, lit (upper case), mid and shade, the light coming from the
top left. The ink outline ('k') is drawn by hand, so the gaps between legs and arms stay open. A figurine stands in
12x16 with its feet on row 14 (row 15 empty); the boss in 16x22, feet on row 20. The game pads each side by 2 pixels
for the wobble.
"""

from pixels import CLEAR, hex_rgba


def grid(text):
    return [r.strip() for r in text.strip().splitlines()]


COLOURS = {
    "k": "1b1424",
    "G": "eef2f7", "g": "a3afc0", "d": "5c6678",      # steel
    "I": "8d97ab", "i": "555e72", "j": "2e3343",      # iron
    "B": "8cbcf0", "b": "4f86c6", "c": "2c5590",      # hero blue
    "R": "e8676a", "r": "b03a44", "q": "6e1f2c",      # enemy red
    "S": "f6d2aa", "s": "d9a477", "z": "9a6a48",      # skin
    "W": "c98f52", "w": "9a6438", "h": "643c22",      # wood, leather
    "M": "eccf8e", "m": "bf9550", "n": "7c5a28",      # brass
    "L": "f4ecdf", "l": "cdbfae", "x": "8c7e7c",      # bone, linen
    "y": "ffe08a", "o": "ff8a2a", "e": "b4441c",      # ember
    "F": "d6a066", "f": "a8723e", "v": "6a4424",      # fur
}

FIGURINES = {
    "hero": grid("""
        ....kk....k.
        ...kMmk..kGk
        ..kGGGgk.kGk
        ..kGkkkk.kGk
        ..kGggdk.kgk
        ...kdddk.kgk
        .kBBBBbbkMMn
        kcBBBbbckSwk
        kcMMMmmnk.k.
        kcBBbbbck...
        kcBbbbbck...
        .kGgkGgk....
        .kGdkGdk....
        kWwhkWwhk...
        kkkkkkkkk...
        ............
    """),
    "brute": grid("""
        ..k......k..
        .kLk....kLk.
        .kLkkkkkklk.
        ..kRRRRrrk..
        ..kRykkyrk..
        ..krLrrLqk..
        .kkrrrrrqkk.
        kRRRRrrrrrqk
        kRrrrrrrrrqk
        kRrwwwwwwrqk
        kRqkwwwwkrqk
        kqk.wwhh.kqk
        .k.krrkqrk..
        ...krqkrqk..
        ..kkkkkkkkk.
        ............
    """),
    "lanceur": grid("""
        ............
        .kkkkkkkkkk.
        kWwwwSwwGGGk
        .kkkkrkkkkk.
        ....krkRRrk.
        ....krkRSsk.
        ....krkRSkk.
        ....krrrrrk.
        ...kRRrrrqk.
        ...kRrrrrqk.
        ...kRrrrqk..
        ...kwwwwhk..
        ...krqkrqk..
        ...khwkhwk..
        ...kkkkkkk..
        ............
    """),
    "garde": grid("""
        ............
        ...kkkk.....
        ..kGGGgk....
        ..kGkkkk.kkk
        ..kGggdkkIik
        ..kgdddkkIik
        .kRRrrqkkIik
        kGRRrrrqkIik
        kGRrrrrqkIik
        kdMMmmnqkIik
        .kRrrrqkkIik
        .kRrkrqkkIik
        .kGdkGdkkiik
        kWwhkWwhkjjk
        kkkkkkkkkkkk
        ............
    """),
    "chien": grid("""
        ............
        ............
        ............
        ............
        ............
        .........kk.
        ........kFfk
        kk.....kFFFk
        kFkkkkrFFkFk
        .kFFFFFrFFFk
        ..kFfffffffk
        ..kfffffffk.
        ..kfk...kfk.
        ..kvk...kvk.
        ..kkk...kkk.
        ............
    """),
    "arbaletrier": grid("""
        ............
        ...kkkk.....
        ..kWWwwk....
        ..kWwwwhk...
        ..kWkSShk...
        ..kwkSkhk.k.
        ...khhhk.kMk
        ..kRRRrkkkMk
        .kRRrrSwwwGk
        .kRrrrrkkkMk
        .kRrrrrq.kMk
        ..kwwwwh..k.
        ..krqkrqk...
        ..khwkhwk...
        ..kkkkkkk...
        ............
    """),
    "poudrier": grid("""
        .........y..
        ........o...
        ....kkkl....
        ...kIIiik...
        ..kIIiiijk..
        ..kIiiiijk..
        .kSkijjjkSk.
        .kSkkkkkkSk.
        .krkSSSSkrk.
        .krkSkSzkrk.
        .kRRrrrrrqk.
        ..kRrrrrqk..
        ..kwwwwwhk..
        ..krqkkrqk..
        ..kkkkkkkk..
        ............
    """),
    "tonneau": grid("""
        .......y....
        ......o.....
        .....l......
        ...kkkkk....
        ..kWwwwhk...
        ..kMmmmnk...
        .kWWwwwwhk..
        .kWwwwwwhk..
        .kWwwwwwhk..
        .kMmmmmmnk..
        .kWwwwwwhk..
        .kWwwwwwhk..
        ..kMmmmnk...
        ..kWwwwhk...
        ...kkkkk....
        ............
    """),
    "bomb": grid("""
        ............
        ............
        ............
        .........y..
        ........o...
        .......l....
        ......kmk...
        ....kkMnkk..
        ...kIIiiijk.
        ..kIIiiiiijk
        ..kIGiiiiijk
        ..kIiiiiijjk
        ..kiiiiijjjk
        ...kiijjjjk.
        ....kkkkkk..
        ............
    """),
    "dummy": grid("""
        ............
        .....kkk....
        ....kFFfk...
        ....kFffk...
        .....kkk....
        kkkkkkWkkkkk
        kWWWWWwwwwhk
        kkkkkLlxkkkk
        ....kLlxk...
        ...kLRrrxk..
        ...kRrLrqk..
        ...kLrrqxk..
        ....kLlxk...
        .....kwk....
        ...kkkwkkk..
        ............
    """),
    "colosse": grid("""
        ................
        ...k.k.k.k......
        ..kMkMkMkMk.....
        ..kMMMmMmnk.....
        .kGGGGGgggdk....
        .kGkkkkkkkdk....
        .kGkokkkokdk....
        .kGgggggggdkkkk.
        kGGGddddddGkIIik
        kGGgkRRRrrkkIIik
        kGgdkRrrrqkkIiik
        kGgdkRrrrqkkIiik
        kgddkRrrrqkkIiik
        kGGdkMMmmnkkIiik
        .kkkkRrrrqkkIiik
        ....kRrrrqkkIiik
        ....kRrqrqkkIiik
        ....kGgkGgkkiijk
        ....kGdkGdk.kjjk
        ....kGdkGdk..kk.
        ...kWwhkWwhk....
        ...kkkkkkkkk....
    """),
}

PAD = 2  # transparent columns on each side of a figurine, room for its wobble


def render(rows):
    """A figurine's image, padded on its sides."""
    return [[CLEAR] * PAD + [hex_rgba(COLOURS[c]) if c != "." else CLEAR for c in row] + [CLEAR] * PAD for row in rows]
