"""films.py <folder with .film files> [...]: puts them into AbilityWorkshop/Art/films.bin, which the shop plays."""
import sys, glob, os, struct
found = {}
for folder in sys.argv[1:]:
    for path in glob.glob(os.path.join(folder, "*.film")): found[os.path.basename(path)[:-5]] = open(path, "rb").read()
def text(s):
    b = s.encode(); n = len(b); head = b""
    while n >= 128: head += bytes([n & 127 | 128]); n >>= 7
    return head + bytes([n]) + b
out = struct.pack("<H", len(found)) + b"".join(text(k) + struct.pack("<i", len(v)) for k, v in sorted(found.items())) + b"".join(v for _, v in sorted(found.items()))
open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../AbilityWorkshop/Art/films.bin"), "wb").write(out)
print(len(found), "films,", len(out) // 1024, "KB")
