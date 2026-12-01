"""Add the game's interface symbols and wrap spacing to a verified base font."""
import bz2
import hashlib
from pathlib import Path
import re
import struct

HASHES = {
    'Regular': ('f9c6a4b42bdf8fb58aff30929c2c78d9160afa72070fc1ab5b894b62f51c41f7',
                'e853f4c3ecc659e2c4f09dc8e034a4e7fe1e0bd4a9c8948846465c824d109419'),
    'Semibold': ('b412223c510dbfeba4fad8dc7bfd421bdb72de885d858529695b0373493a12d3',
                 'c8400f981b99f7d1456ee3203c73bd1085cb8f330d5c6f1970ac04f3b39cb0a6'),
}

def add_icons(base, weight):
    patch = Path(__file__).with_name(f'icons-{weight}.bsdiff').read_bytes()
    known_patch,known_output = HASHES[weight]
    if hashlib.sha256(patch).hexdigest()!=known_patch:
        raise ValueError('场景符号差分未通过校验。')
    magic,cs,ds,size = struct.unpack_from('<8sQQQ',patch)
    if magic!=b'BSDIFF40' or not 0 < size <= 12_000_000:
        raise ValueError('场景字体差分格式无效。')
    control = bz2.decompress(patch[32:32+cs])
    delta = bz2.decompress(patch[32+cs:32+cs+ds])
    extra = bz2.decompress(patch[32+cs+ds:])
    out = bytearray()
    src = d = x = 0
    for common,add,seek in struct.iter_unpack('<QQQ',control):
        if seek & (1<<63):
            seek = -(seek & ((1<<63)-1))
        if src < 0 or src+common > len(base) or d+common > len(delta) or x+add > len(extra):
            raise ValueError('场景字体差分越界。')
        pos = len(out)
        out.extend(base[src:src+common])
        for span in re.finditer(b'[^\x00]+', delta[d:d+common]):
            for i,value in enumerate(span[0],pos+span.start()):
                out[i] = (out[i]+value)%256
        out.extend(extra[x:x+add])
        src += common+seek
        d += common
        x += add
    if len(out)!=size or hashlib.sha256(out).hexdigest()!=known_output:
        raise ValueError('场景字体生成结果校验失败。')
    return bytes(out)
