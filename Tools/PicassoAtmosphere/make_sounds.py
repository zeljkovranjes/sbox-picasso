"""Authors the Picasso menu's sounds (Assets/sounds/picasso/*.wav) from scratch: python3 make_sounds.py.

Everything is synthesised (numpy only), so there is nothing to license:
- room_tone.wav: 16 s (22.05 kHz) of soft, dark room air (pink-brown noise rolled off above ~500 Hz, a breath of high air), made
  in the frequency domain so it loops seamlessly; about -40 LUFS.
- ui_hover.wav: an 18 ms tick, a band of soft noise round 4 kHz, peak about -32 dBFS.
- ui_select.wav: a 50 ms click with a little body, peak about -22 dBFS.
- ui_confirm.wav: the click and a quiet two-note glass chime (C6 + G6) fading over 0.4 s, peak about -24 dBFS.
"""
import os
import wave

import numpy as np

RATE = 44100
# The room tone has nothing above ~12 kHz worth keeping: half the rate keeps the file small
ROOM_RATE = 22050
ROOM_SECONDS = 16.0
OUT = os.path.join( os.path.dirname( os.path.abspath( __file__ ) ), "..", "..", "Assets", "sounds", "picasso" )
rng = np.random.default_rng( 7 )


def write( name, samples, rate = RATE ):
	samples = np.clip( samples, -1.0, 1.0 )
	data = ( samples * 32767.0 ).astype( "<i2" ).tobytes()
	with wave.open( os.path.join( OUT, name ), "wb" ) as w:
		w.setnchannels( 1 )
		w.setsampwidth( 2 )
		w.setframerate( rate )
		w.writeframes( data )


def peak_to( samples, dbfs ):
	return samples / np.max( np.abs( samples ) ) * 10 ** ( dbfs / 20.0 )


def shaped_noise( seconds, shape, rate = RATE ):
	"""White noise shaped in the frequency domain by shape( freqs ): circular, so it loops without a seam."""
	n = int( seconds * rate )
	spectrum = np.fft.rfft( rng.standard_normal( n ) )
	freqs = np.fft.rfftfreq( n, 1.0 / rate )
	return np.fft.irfft( spectrum * shape( np.maximum( freqs, 1.0 ) ), n )


def room_tone():
	def shape( f ):
		body = f ** -0.6 / ( 1.0 + ( f / 500.0 ) ** 2 )        # pink-brown, rolled off above 500 Hz
		body *= 1.0 / ( 1.0 + ( 35.0 / f ) ** 4 )              # nothing under ~35 Hz (no rumble)
		air = 0.012 / ( 1.0 + ( 6000.0 / f ) ** 2 ) / ( 1.0 + ( f / 12000.0 ) ** 2 )
		return body + air
	tone = shaped_noise( ROOM_SECONDS, shape, ROOM_RATE )
	# A very slow swell (two whole cycles over the loop, so it stays seamless): +-1.5 dB
	t = np.arange( len( tone ) ) / ROOM_RATE
	tone *= 10 ** ( 1.5 * np.sin( 2 * np.pi * t * 2.0 / ROOM_SECONDS ) / 20.0 )
	return peak_to( tone, -25.3 )


def envelope( n, attack, decay ):
	t = np.arange( n ) / RATE
	return np.minimum( t / attack, 1.0 ) * np.exp( -t / decay )


def hover():
	n = int( 0.018 * RATE )
	t = np.arange( n ) / RATE
	band = shaped_noise( n / RATE, lambda f: np.exp( -( ( f - 4200.0 ) / 1400.0 ) ** 2 ) )
	tick = band * envelope( n, 0.0006, 0.0032 ) + 0.35 * np.sin( 2 * np.pi * 3100.0 * t ) * envelope( n, 0.0004, 0.0035 )
	return peak_to( tick, -32.0 )


def click( seconds ):
	n = int( seconds * RATE )
	t = np.arange( n ) / RATE
	snap = shaped_noise( n / RATE, lambda f: np.exp( -( ( f - 2600.0 ) / 1500.0 ) ** 2 ) ) * envelope( n, 0.0005, 0.0025 )
	tone = np.sin( 2 * np.pi * 1500.0 * t ) * envelope( n, 0.0006, 0.006 )
	body = np.sin( 2 * np.pi * 230.0 * t ) * envelope( n, 0.002, 0.012 )
	return snap * 0.8 + tone * 0.5 + body * 0.6


def select():
	return peak_to( click( 0.05 ), -22.0 )


def confirm():
	n = int( 0.5 * RATE )
	t = np.arange( n ) / RATE
	sound = np.zeros( n )
	c = click( 0.05 )
	sound[: len( c )] += c / np.max( np.abs( c ) )
	start = int( 0.012 * RATE )
	tail = t[: n - start]
	chime = 0.32 * np.sin( 2 * np.pi * 1046.5 * tail ) * envelope( len( tail ), 0.004, 0.16 )
	chime += 0.22 * np.sin( 2 * np.pi * 1568.0 * tail ) * envelope( len( tail ), 0.004, 0.11 )
	chime += 0.06 * np.sin( 2 * np.pi * 3139.0 * tail ) * envelope( len( tail ), 0.002, 0.05 )
	sound[start:] += chime
	# The last 40 ms fade to silence
	sound[-int( 0.04 * RATE ):] *= np.linspace( 1.0, 0.0, int( 0.04 * RATE ) )
	return peak_to( sound, -24.0 )


if __name__ == "__main__":
	os.makedirs( OUT, exist_ok = True )
	write( "room_tone.wav", room_tone(), ROOM_RATE )
	write( "ui_hover.wav", hover() )
	write( "ui_select.wav", select() )
	write( "ui_confirm.wav", confirm() )
