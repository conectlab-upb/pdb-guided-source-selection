"""pdb_reader.py - minimal reader for Windows PDB files (MSF 7.00) written by the .NET Framework C# compiler.
checksums(pdb)  -> {source path (lower case): (algorithm, hex checksum)}
file_types(pdb) -> {source path (lower case): set of type names}, for files with executable code"""
import struct, collections

def msf_streams(data):
    assert data[:32].startswith(b"Microsoft C/C++ MSF 7.00")
    bs, fpm, nblocks, dirsize, _ = struct.unpack_from("<IIIII", data, 32)
    dirmap = struct.unpack_from("<I", data, 52)[0]
    ndb = (dirsize + bs - 1) // bs
    dblocks = struct.unpack_from(f"<{ndb}I", data, dirmap * bs)
    d = b"".join(data[b * bs:(b + 1) * bs] for b in dblocks)[:dirsize]
    n = struct.unpack_from("<I", d, 0)[0]
    sizes = struct.unpack_from(f"<{n}I", d, 4)
    off = 4 + 4 * n
    out = []
    for sz in sizes:
        if sz == 0xFFFFFFFF:
            out.append(b""); continue
        nb = (sz + bs - 1) // bs
        blks = struct.unpack_from(f"<{nb}I", d, off); off += 4 * nb
        out.append(b"".join(data[b * bs:(b + 1) * bs] for b in blks)[:sz])
    return out

def named_streams(s1):
    # PDB info stream: ver, sig, age, guid(16), then named stream map
    off = 28
    strsz = struct.unpack_from("<I", s1, off)[0]; off += 4
    strs = s1[off:off + strsz]; off += strsz
    size, cap = struct.unpack_from("<II", s1, off); off += 8
    nw = struct.unpack_from("<I", s1, off)[0]; off += 4
    present = struct.unpack_from(f"<{nw}I", s1, off); off += 4 * nw
    nd = struct.unpack_from("<I", s1, off)[0]; off += 4 + 4 * nd
    res = {}
    for i in range(cap):
        if present[i // 32] >> (i % 32) & 1:
            k, v = struct.unpack_from("<II", s1, off); off += 8
            name = strs[k:strs.index(b"\0", k)].decode("utf-8", "replace")
            res[name] = v
    return res

ALG = {"406ea660-64cf-4c82-b6f0-42d48172a799": "MD5", "ff1816ec-aa5e-4d10-87f7-6f4963833460": "SHA1",
       "8829d00f-11b8-4213-878b-770e8597ac16": "SHA256"}

def guid(b):
    a, b2, c = struct.unpack_from("<IHH", b, 0)
    return f"{a:08x}-{b2:04x}-{c:04x}-{b[8:10].hex()}-{b[10:16].hex()}"

def checksums(pdb):
    st = msf_streams(open(pdb, "rb").read()); res = {}
    for name, i in named_streams(st[1]).items():
        if not name.lower().startswith("/src/files/"): continue
        s = st[i]; cb = struct.unpack_from("<I", s, 64)[0]
        res[name[11:].lower()] = (ALG.get(guid(s[48:64]), "unknown"), s[72:72 + cb].hex())
    return res

def file_types(pdb):
    d = msf_streams(open(pdb, "rb").read())[3]
    modsz, scsz, smsz, srcsz = struct.unpack_from("<iiii", d, 24)
    off, mods = 64, []
    while off < 64 + modsz:
        p = off + 64; e = d.index(b"\0", p); e2 = d.index(b"\0", e + 1)
        mods.append(d[p:e].decode("utf-8", "replace")); off = (e2 + 1 + 3) & ~3
    s = d[64 + modsz + scsz + smsz:][:srcsz]
    nm = struct.unpack_from("<H", s, 0)[0]; cnt = struct.unpack_from(f"<{nm}H", s, 4 + 2 * nm)
    tot = sum(cnt); offs = struct.unpack_from(f"<{tot}I", s, 4 + 4 * nm); names = s[4 + 4 * nm + 4 * tot:]
    m = collections.defaultdict(set); i = 0
    for mi, c in enumerate(cnt):
        for _ in range(c):
            o = offs[i]; i += 1
            n = names[o:names.index(b"\0", o)].decode("utf-8", "replace")
            m[n.lower()].add(mods[mi])
    return m
