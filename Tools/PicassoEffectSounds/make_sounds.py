"""Authors the effects' bundled sounds (Assets/sounds/picasso/fx/*.wav and their .sound events): python3 make_sounds.py.

Everything is synthesised (numpy only, fixed seed), so there is nothing third-party to license. Each named sound is
short (at most 1.2 s), mono, 44.1 kHz, peaking at -6 dBFS before the event's own volume, with soft edges (no clicks).
tone.wav (440 Hz sine) and noise.wav (soft noise) are 2 s beds that Sound.Tone, Sound.Sweep and Sound.Noise play
pitched and stopped by the effect (scripts can't fill a sound buffer). The .sound events are 3D (distance attenuation
on, 1,500 inch reach), so a sound plays where the effect is.
"""
import json
import os
import wave

import numpy as np

RATE = 44100
OUT = os.path.join( os.path.dirname( os.path.abspath( __file__ ) ), "..", "..", "Assets", "sounds", "picasso", "fx" )
rng = np.random.default_rng( 11 )


def t_of( seconds ):
	return np.arange( int( seconds * RATE ) ) / RATE


def fade( x, attack = 0.004, release = 0.03 ):
	n = len( x )
	a = max( 1, int( attack * RATE ) )
	r = max( 1, int( release * RATE ) )
	env = np.ones( n )
	env[:a] = np.linspace( 0.0, 1.0, a )
	env[-r:] = np.minimum( env[-r:], np.linspace( 1.0, 0.0, r ) )
	return x * env


def peak( x, dbfs = -6.0 ):
	m = np.max( np.abs( x ) )
	return x if m == 0 else x / m * 10 ** ( dbfs / 20.0 )


def sweep( f0, f1, seconds, curve = 1.0 ):
	t = t_of( seconds )
	k = ( t / seconds ) ** curve
	f = f0 + ( f1 - f0 ) * k
	return np.sin( 2 * np.pi * np.cumsum( f ) / RATE ), t


def noise( seconds ):
	return rng.standard_normal( int( seconds * RATE ) )


def lowpass( x, cutoff ):
	# One-pole low-pass
	a = np.exp( -2 * np.pi * cutoff / RATE )
	y = np.zeros_like( x )
	acc = 0.0
	for i in range( len( x ) ):
		acc = ( 1 - a ) * x[i] + a * acc
		y[i] = acc
	return y


def highpass( x, cutoff ):
	return x - lowpass( x, cutoff )


def zap():
	s, t = sweep( 2400, 180, 0.25, 0.5 )
	return s * np.exp( -t / 0.09 ) + 0.15 * noise( 0.25 ) * np.exp( -t / 0.03 )


def laser():
	s, t = sweep( 1800, 600, 0.35, 1.0 )
	square = np.sign( s ) * 0.4 + s * 0.6
	return square * np.exp( -t / 0.14 )


def pop():
	s, t = sweep( 900, 220, 0.08, 1.0 )
	return s * np.exp( -t / 0.025 )


def chime():
	t = t_of( 1.1 )
	x = sum( a * np.sin( 2 * np.pi * f * t ) * np.exp( -t / d ) for f, a, d in [ ( 1046.5, 1.0, 0.45 ), ( 1568.0, 0.6, 0.35 ), ( 2093.0, 0.3, 0.25 ) ] )
	return x


def whoosh():
	t = t_of( 0.6 )
	env = np.sin( np.pi * t / 0.6 ) ** 2
	n = noise( 0.6 )
	# A band that sweeps up: low-pass, then high-pass, mixed by time
	return ( lowpass( n, 1800 ) * ( 1 - t / 0.6 ) + highpass( lowpass( n, 5000 ), 900 ) * ( t / 0.6 ) ) * env


def sparkle():
	t = t_of( 0.7 )
	x = np.zeros_like( t )
	for k in range( 9 ):
		start = rng.uniform( 0.0, 0.45 )
		f = rng.uniform( 2600, 5200 )
		tt = np.clip( t - start, 0, None )
		x += ( t >= start ) * np.sin( 2 * np.pi * f * tt ) * np.exp( -tt / 0.05 ) * rng.uniform( 0.4, 1.0 )
	return x


def thump():
	s, t = sweep( 140, 45, 0.35, 0.7 )
	return s * np.exp( -t / 0.12 ) + 0.2 * lowpass( noise( 0.35 ), 400 ) * np.exp( -t / 0.02 )


def buzz():
	t = t_of( 0.45 )
	saw = 2 * ( ( 110 * t ) % 1.0 ) - 1
	return lowpass( saw, 2500 ) * ( 0.6 + 0.4 * np.sin( 2 * np.pi * 18 * t ) )


def coin():
	t = t_of( 0.45 )
	a = np.sin( 2 * np.pi * 988 * t ) * ( t < 0.08 )
	b = np.sin( 2 * np.pi * 1319 * t ) * ( t >= 0.08 ) * np.exp( -np.clip( t - 0.08, 0, None ) / 0.12 )
	return np.sign( a + b ) * 0.3 + ( a + b ) * 0.7


def powerup():
	s, t = sweep( 220, 1320, 0.7, 1.3 )
	return s * ( 0.5 + 0.5 * np.sin( 2 * np.pi * 14 * t ) ) * np.minimum( t / 0.05, 1.0 )


def powerdown():
	s, t = sweep( 1100, 140, 0.8, 0.8 )
	return s * np.exp( -t / 0.5 )


def boom():
	t = t_of( 1.2 )
	n = lowpass( lowpass( noise( 1.2 ), 900 ), 300 )
	s, _ = sweep( 90, 35, 1.2, 0.6 )
	return n * np.exp( -t / 0.35 ) * 3.0 + s * np.exp( -t / 0.25 )


def click():
	t = t_of( 0.04 )
	return highpass( noise( 0.04 ), 1500 ) * np.exp( -t / 0.006 )


def heartbeat():
	t = t_of( 0.8 )
	def beat( at, gain ):
		tt = np.clip( t - at, 0, None )
		return ( t >= at ) * np.sin( 2 * np.pi * ( 60 - 20 * np.clip( tt / 0.1, 0, 1 ) ) * tt ) * np.exp( -tt / 0.07 ) * gain
	return beat( 0.0, 1.0 ) + beat( 0.22, 0.75 )


def magic():
	t = t_of( 1.0 )
	x = np.zeros_like( t )
	for k, f in enumerate( [ 784, 988, 1175, 1568 ] ):
		start = k * 0.09
		tt = np.clip( t - start, 0, None )
		x += ( t >= start ) * np.sin( 2 * np.pi * f * tt ) * np.exp( -tt / 0.3 )
	glitter = sparkle()
	x[: len( glitter )] += 0.25 * glitter
	return x


def bell():
	t = t_of( 1.2 )
	partials = [ ( 1.0, 1.0, 0.9 ), ( 2.76, 0.5, 0.45 ), ( 5.40, 0.25, 0.25 ), ( 8.93, 0.12, 0.15 ) ]
	return sum( a * np.sin( 2 * np.pi * 523.25 * r * t ) * np.exp( -t / d ) for r, a, d in partials )


def tone():
	# Sustained 440 Hz sine for Sound.Tone and Sound.Sweep: played at hz / 440 and stopped (with a fade) by the effect
	t = t_of( 2.0 )
	return np.sin( 2 * np.pi * 440.0 * t )


def noise_bed():
	# Sustained soft noise for Sound.Noise, stopped by the effect
	return lowpass( noise( 2.0 ), 3500 )


SOUNDS = {
	"zap": zap, "laser": laser, "pop": pop, "chime": chime, "whoosh": whoosh, "sparkle": sparkle, "thump": thump,
	"buzz": buzz, "coin": coin, "powerup": powerup, "powerdown": powerdown, "boom": boom, "click": click,
	"heartbeat": heartbeat, "magic": magic, "bell": bell, "tone": tone, "noise": noise_bed,
}


def write_wav( name, x ):
	data = ( np.clip( x, -1.0, 1.0 ) * 32767.0 ).astype( "<i2" ).tobytes()
	with wave.open( os.path.join( OUT, name + ".wav" ), "wb" ) as w:
		w.setnchannels( 1 )
		w.setsampwidth( 2 )
		w.setframerate( RATE )
		w.writeframes( data )


def write_event( name ):
	event = {
		"UI": False,
		"Volume": "1",
		"Pitch": "1",
		"Decibels": 70,
		"SelectionMode": "Random",
		"Sounds": [ "sounds/picasso/fx/" + name + ".vsnd" ],
		"OcclusionEnabled": False,
		"ReverbEnabled": False,
		"AirAbsorption": False,
		"Transmission": False,
		"Doppler": False,
		"DistanceAttenuation": True,
		"Distance": 1500,
		"DefaultMixer": { "Name": "unknown", "Id": "00000000-0000-0000-0000-000000000000" },
		"__references": [],
		"__version": 1,
	}
	with open( os.path.join( OUT, name + ".sound" ), "w" ) as f:
		json.dump( event, f, indent = 2 )


if __name__ == "__main__":
	os.makedirs( OUT, exist_ok = True )
	for name, make in SOUNDS.items():
		x = fade( peak( make() ) )
		write_wav( name, x )
		write_event( name )
		print( f"{name}: {len( x ) / RATE:.2f} s" )
