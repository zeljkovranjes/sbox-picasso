"""Makes the menu glass's grain tile (Assets/ui/atmosphere/grain.png): python3 make_grain.py.

128x128, tiles seamlessly: white with soft noise in alpha (light specks over about half the pixels, the rest clear).
The stylesheet's opacity sets how strong it is. Procedural (numpy), nothing third-party.
"""
import os
import struct
import zlib

import numpy as np

SIZE = 128
OUT = os.path.join( os.path.dirname( os.path.abspath( __file__ ) ), "..", "..", "Assets", "ui", "atmosphere", "grain.png" )


def chunk( kind, data ):
	return struct.pack( ">I", len( data ) ) + kind + data + struct.pack( ">I", zlib.crc32( kind + data ) & 0xFFFFFFFF )


if __name__ == "__main__":
	rng = np.random.default_rng( 11 )
	noise = rng.random( ( SIZE, SIZE ) )
	# A 3x3 blur that wraps, so the tile stays seamless and the grain soft
	soft = sum( np.roll( np.roll( noise, dy, 0 ), dx, 1 ) for dy in ( -1, 0, 1 ) for dx in ( -1, 0, 1 ) ) / 9
	soft = ( soft - soft.mean() ) / soft.std()
	image = np.zeros( ( SIZE, SIZE, 4 ), np.uint8 )
	image[..., 0:3] = 255
	image[..., 3] = np.clip( soft * 90, 0, 255 ).astype( np.uint8 )
	rows = b"".join( b"\x00" + image[y].tobytes() for y in range( SIZE ) )
	png = b"\x89PNG\r\n\x1a\n" + chunk( b"IHDR", struct.pack( ">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0 ) ) + chunk( b"IDAT", zlib.compress( rows, 9 ) ) + chunk( b"IEND", b"" )
	os.makedirs( os.path.dirname( OUT ), exist_ok = True )
	with open( OUT, "wb" ) as f:
		f.write( png )
