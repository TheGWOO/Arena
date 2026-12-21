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
    "V": "7a6b94", "P": "4a3f60", "u": "2f2742",      # raven, black-violet feathers
    "T": "a8a096", "t": "777070", "p": "4a4450",      # stone
    "A": "b5d77e", "a": "79a24a", "Z": "44622a",      # moss
    "O": "d19256", "N": "8e5428", "H": "4e2a16",      # bronze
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
    # a charger: a horned bull-man, head low
    "taureau": grid("""
        ............
        ............
        ..kkk.......
        .kRRRkk...k.
        kRRRRrrkkkLk
        kRRrrrkLLLlk
        kRrrrkRkkkxk
        kRrrrkRyrrk.
        kRrrqkRrrrqk
        kRrqkkrrrqqk
        kMmnk.kqqMsk
        kRrrqkkkkkk.
        krqk.krqk...
        khhk.khhk...
        kkkk.kkkk...
        ............
    """),
    # flies: a raven, wing raised
    "corbeau": grid("""
        ............
        kk.k........
        kVkVkk......
        kVVPVVkkkk..
        kVPPPVkVVVk.
        kVPPPVkVRVIk
        .kuPPVkVVPk.
        ..kuPVVVPPk.
        ..kVPPPPPuk.
        kkkVPPPPuuk.
        kVVPPPPuuk..
        .kkkuuukkk..
        ....kRkRk...
        ....kkkkk...
        ............
        ............
    """),
    # heavy: a squat block of stone, moss on the shoulders
    "golem": grid("""
        ............
        ............
        ............
        ....kkkk....
        .kkkTTtpkkk.
        kAAkTyotkaZk
        kTAAkkkkAaZk
        kTtTTTttttpk
        kTtTTRrtttpk
        kTtTtrqttppk
        kTtkTtttktpk
        kTTkTttpkTpk
        ktpkkkkkktpk
        kkkkTpkTpkkk
        ...kkkkkkk..
        ............
    """),
    # a boss with a shell: a horned beetle, 16x22, feet on row 20
    "scarabee": grid("""
        ................
        ................
        ..........kkkkk.
        ...kkkkk.kIIIIik
        .kkGOOOOkkIkkkik
        kGOOOOOONkIk.kik
        kOOONNNNHkIk.kjk
        kOONNNNHkOIk..k.
        kONNNNNHkONNk...
        kONNNNNHkONNkkk.
        kONNNNNHkONNkIik
        kNNNNNNHkNNkIIik
        kNNNNNHHkNHkIRik
        kHHHHHHHkHHkijjk
        .kHHHHHkkkkkkkk.
        .kRRrrrrrrrrrqk.
        kRRkkrk..krkkrrk
        kRk.kRk..kRk.kRk
        krk.krk..krk.krk
        kqk.kqk..kqk.kqk
        kkk.kkk..kkk.kkk
        ................
    """),
    # the final boss: a horned titan, 22x28, feet on row 26
    "behemoth": grid("""
        ......................
        .kk................kk.
        kLLk..............kxxk
        kLlk..............klxk
        kLlxk............kLlxk
        .kLlxk..kkkkkk..kLlxk.
        ..kLlxkkRRRrrqkkLlxk..
        ...kxxkRRRRrrrqkLLk...
        ....kkRRRRrrqqqqkk....
        ...kkkRkkkkkkkkqkkk...
        ..kRRkRyokrrkyoqkqqk..
        .kRRRkRrrrrrrrrqkqqqk.
        kRRRrrkRLrrrrxqkrrqqqk
        kRRrrrrkLkkkkxkrrrrqqk
        kRRrrrkMMMMnnnnkrrrqqk
        kRrrrrkMGGIIiijkrrrrqk
        kRrrrrkMGIIiiijkrrrrqk
        kRrrrrkMGIIiiijkrrrrqk
        kRrrrqkMIIIiijjkrrrrqk
        kRrrrqkMIIIiijjkrrrrqk
        kRrrrqkkMIIijjnkrrrrqk
        kRrrqk.kMIijjnk.krrrqk
        kLlqkkwwkMnnnkwwkkrlxk
        kLkLkWwwwkMnkwwwhkxkxk
        ....kRrrqk..krrrqk....
        ....kWwwhk..kwwwhk....
        ....kkkkkk..kkkkkk....
        ......................
    """),
    # the second hero, the Rôdeur: hood and short cape in leather, a short bow held forward
    "rodeur": grid("""
        ..k.........
        .kWk.....kk.
        kWWWwkk.kWWk
        kWwwwWWkLkWk
        .kwhSkSkL.Wk
        kWwhSsskL.Wk
        kWhBBBbkLkWk
        kwhBBbBbSSwk
        kwhBbbbklkwk
        kkhwwwhkl.wk
        .kBBbbcklkwk
        .kBbkBckkwhk
        .kBbkBck.kk.
        kWwhkWwhk...
        kkkkkkkkk...
        ............
    """),
}

PAD = 2  # transparent columns on each side of a figurine, room for its wobble


def render(rows):
    """A figurine's image, padded on its sides."""
    return [[CLEAR] * PAD + [hex_rgba(COLOURS[c]) if c != "." else CLEAR for c in row] + [CLEAR] * PAD for row in rows]
