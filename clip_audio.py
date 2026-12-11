import math
import random
import struct
import sys
import wave


RATE = 48000
LENGTH = 21.6
TAU = 2 * math.pi
left = [0.0] * round(RATE * LENGTH)
right = [0.0] * len(left)
rng = random.Random(481)


def add(at, duration, amplitude, pan, sound):
    start = round(at * RATE)
    end = min(len(left), start + round(duration * RATE))
    a = amplitude * math.sqrt(0.5 * (1 - pan))
    b = amplitude * math.sqrt(0.5 * (1 + pan))
    for sample in range(max(start, 0), end):
        t = (sample - start) / RATE
        fade = min(1, (duration - t) * 60)
        value = fade * sound(t)
        left[sample] += value * a
        right[sample] += value * b


def pitch(note):
    return 440 * 2 ** ((note - 69) / 12)


def pluck(at, note, amplitude, pan=0, lifetime=.46):
    frequency = pitch(note)
    def sound(t):
        phase = TAU * frequency * t
        return (1 - math.exp(-t * 340)) * (
            math.sin(phase) * math.exp(-t * 7)
            + .24 * math.sin(phase * 2.003) * math.exp(-t * 14)
            + .13 * math.sin(phase * 3.98) * math.exp(-t * 27)
        )
    add(at, lifetime, amplitude, pan, sound)


def tick(at, amplitude, pan=0, roll=1):
    def sound(t):
        return (1 - math.exp(-t * 650)) * math.exp(-t * 100 / roll) * (
            .57 * (rng.random() * 2 - 1) + .43 * math.sin(TAU * 650 * t))
    add(at, .08 * roll, amplitude, pan, sound)


def glide(at, initial, end, duration, amplitude, pan=0):
    def sound(t):
        phase = TAU * (initial * t + (end - initial) * t * t / (2 * duration))
        return (math.sin(phase) + .22 * math.sin(2 * phase)) * math.sin(math.pi * t / duration) ** 1.2
    add(at, duration, amplitude, pan, sound)


# A little original muted-pluck tune, with the night shift on a harder downbeat.
day_notes = (64, None, 67, 71, 69, None, 64, None, 62, 65, None, 69)
for index, note in enumerate(day_notes):
    if note is not None:
        pluck(.07 + index * .27, note, .135, -.12 + .13 * (index % 3))
for index, note in enumerate((40, 47, 43, 45)):
    pluck(.07 + index * .81, note, .165, -.14)

progression = (
    (45, (69, 72, None, 76, 74, None, 72, None)),
    (43, (67, 71, None, 74, 72, 71, None, 67)),
    (41, (65, None, 69, 72, 74, None, 72, 69)),
    (40, (64, None, 68, 71, None, 74, 71, 68)),
)
for bar in range(9):
    root, notes = progression[bar % len(progression)]
    start = 3.4 + bar * 2.04
    for beat in range(4):
        pos = start + .51 * beat
        pluck(pos, root + (7 if beat == 2 else 0), .17 if beat % 2 == 0 else .09, -.11)
        tick(pos + .254, .045, .28, .7)
    for n, note in enumerate(notes):
        if note is not None:
            pluck(start + .255 * n, note, .109, .22 if n % 2 else -.24, .38)

# Foley follows the same beat marks as the pet's rendered motion.
glide(3.38, 180, 820, .17, .29)
glide(3.53, 350, 85, .20, .17)
for i in range(7):
    tick(4.93 + i * .303, .088 + .017 * (i % 2), -.58 + i * .16, 1.14)
for pos in (8.49, 9.27, 10.02):
    tick(pos, .21, .16, 1.25)
glide(10.44, 360, 1000, .16, .125, .25)
glide(11.63, 290, 133, .21, .29, .14)
tick(11.71, .17, .08, 2.1)
for pos in (14.43, 16.71):
    glide(pos, 270, 118, .14, .25, .36)
    tick(pos + .14, .11, .44, 1.58)
for pos in (17.94, 18.25, 18.55):
    tick(pos, .095, -.19, .98)
tick(19.40, .27, .14, 1.25)
for i, note in enumerate((76, 81, 84)):
    pluck(19.44 + i * .068, note, .21, .17, .63)
pluck(21.06, 45, .17)
for i, note in enumerate((69, 72, 76)):
    pluck(21.00 + i * .044, note, .17, .08, .59)

with wave.open(sys.argv[1], "wb") as target:
    target.setnchannels(2)
    target.setsampwidth(2)
    target.setframerate(RATE)
    pcm = bytearray(len(left) * 4)
    for i, (a, b) in enumerate(zip(left, right)):
        fade = min(1, (len(left) - i) / (RATE * .13))
        struct.pack_into("<hh", pcm, i * 4, round(math.tanh(a * 1.27) * 28000 * fade),
                         round(math.tanh(b * 1.27) * 28000 * fade))
    target.writeframes(pcm)
