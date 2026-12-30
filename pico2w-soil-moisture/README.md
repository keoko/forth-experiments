# Soil moisture — a capacitive sensor on the ADC

Reads an analog capacitive soil moisture sensor (the common "v1.2" / "v2.0"
board with GND / VCC / AOUT pins) through the ADC and shows it on the I2C LCD,
updated every second by a background task:

```
moisture: 42%
adc:      2286
```

## How the sensor works

The probe is one plate of a capacitor; the soil around it is the dielectric.
Water raises the capacitance, and a small timer chip on the board (a 555)
turns that into a voltage on AOUT. **Wetter soil gives a lower voltage.**

Unlike the cheap resistive forks, there's no bare metal in the soil, so the
probe doesn't corrode.

![Two capacitive soil moisture sensors side by side: V2.0.0 (HW-390) on the left, v1.2 on the right](sensors-v2.0.0-and-v1.2.jpg)

The two boards tested here: V2.0.0 (HW-390) on the left, v1.2 on the right.
Both work at 3.3 V and settle within about 1.5 seconds of being dipped in water, but
their readings differ, so each needs its own calibration:

| Board | Dry in air | In water |
|-------|-----------|----------|
| V2.0.0 (output pin printed `AUOT`) | 3385 | 1271 |
| v1.2 | 2717 | 1103 |

## Circuit

The I2C LCD stays wired as in
[pico2w-hello-lcd-i2c](../pico2w-hello-lcd-i2c/README.md#circuit). Add the
sensor:

```
Sensor   →  Pico 2W
──────────────────────────────
GND      →  Pin 33  (GND)
VCC      →  Pin 36  (3V3 OUT)
AOUT     →  GP26    (pin 31, ADC channel 0)
```

> **Power it from 3V3, not VBUS.** The ADC pins (GP26–GP29) are the RP2350
> pins that are **not** 5 V tolerant. A v1.2 board with a working 3.3 V
> regulator (the 3-pin chip marked `662K`) keeps AOUT below 3.3 V even at 5 V.
> Clones whose regulator is missing or bypassed can go higher. At 3.3 V on VCC,
> AOUT can never exceed 3.3 V, whatever the board.
>
> Most boards use a TLC555 timer, which works fine at 3.3 V. Some clones use an
> NE555, which needs more than 4.5 V (see Troubleshooting).

Only push the probe in up to the line printed on the board: the electronics
above it aren't waterproof.

## Files

- `soil-moisture.fs`: ADC reading, calibration, display task
- `sensors-v2.0.0-and-v1.2.jpg`: photo of the two tested boards
- [`../lib/lcd-i2c.fs`](../lib/lcd-i2c.fs): the shared I2C LCD driver

## Run

If another experiment with a background task has run since the last boot, or
the standalone app is installed, reboot or `make unflash` first. Then, from the
repository root:

```bash
make load LOAD_FILE=pico2w-soil-moisture/soil-moisture.fs
make repl
```

### Calibrate first

Every sensor reads a little differently, so the program needs to know which
readings mean 0 % and 100 %. At the REPL, with the probe dry in the air:

```forth
calibrate-dry
```

```
dry-raw = 2954
```

Then with the probe in a glass of water, up to the line:

```forth
calibrate-wet
```

```
wet-raw = 1342
```

The values are kept in RAM until the next reboot. To keep them, put your
numbers in the `dry-raw` / `wet-raw` lines of `soil-moisture.fs`.

### Start it

```forth
start-moisture
```

The prompt comes straight back. Move the probe between air, water, and soil and
watch the LCD. From the REPL, or without opening it:

```forth
percent @ .    \ e.g. 42
raw @ .        \ the averaged ADC reading
```

```bash
make send CMD='percent @ .'
```

You can calibrate again while it runs. The task picks up the new values on its
next update.

### Troubleshooting

If the reading barely changes between air and water, check the wiring first.
Unplug AOUT, then at the REPL run `init-sensor read-raw .` twice: once with a
jumper from GP26 to GND, and once with a jumper from GP26 to 3V3. It should
print close to `0` and close to `4095`. If it does, the Pico side is fine. Plug
AOUT back in and check that it really goes to GP26 (pin 31), and that the
sensor's GND and VCC are on GND and 3V3 OUT.

If the wiring is right, look at the board:

| What to look for | Effect |
|---|---|
| The 8-pin timer chip says NE555, not TLC555 or 7555 | It barely runs at 3.3 V, so the output hardly moves |
| Empty pads where the 1 MΩ resistor (`105`, often R4) next to AOUT should be | The output capacitor never drains, so the reading sticks or drifts slowly |

For more on faulty boards and how to fix them, see the video
[Capacitive Soil Moisture Sensors don't work correctly + Fix for v2.0 v1.2](https://www.youtube.com/watch?v=IGP38bz-K48)
by Flaura - Smart Plant Pot.

## How it works

| Step | Word | What it does |
|------|------|--------------|
| Set up the pin | `init-sensor` | `adc-pin` switches GP26 from digital I/O to the ADC, then the first reading, which comes out far too low, is thrown away |
| Read | `read-raw` | `pin-adc-chan` turns GP26 into ADC channel 0; reads it 16 times and averages |
| Convert | `raw>percent` | Straight line from `dry-raw` (0 %) to `wet-raw` (100 %) |
| Display | `show-moisture` | Prints both values with pictured numeric output (`<# ... #>`) |
| Loop | `moisture-loop` | Reads, displays, waits a second with `ms`, so the REPL keeps running |

### From counts to percent

```
percent = (dry-raw − raw) × 100 / (dry-raw − wet-raw)
```

The order `dry-raw − raw` makes the percent rise as the reading falls. For
example, with `dry-raw` 3000 and `wet-raw` 1300, raw 2286 gives
(3000 − 2286) × 100 / 1700 = 42 %.

Everything stays in integers: multiplying by 100 *before* dividing keeps
the precision, and `/` truncates toward a whole percent. Readings outside the
calibrated range, like drier than `dry-raw`, are clamped to 0–100 with
`0 max 100 min`. `1 max` on the divisor avoids a division by zero if both
calibration points come out the same.

Real soil rarely reaches 100 %: water in a glass is wetter than any soil.
Watch what the reading does in your plant pot just after watering and a few
days later. Those two numbers are your "water now" and "fine" marks.

### `value` instead of `constant`

`dry-raw` and `wet-raw` are `value`s, so `calibrate-dry` can change them with
`to dry-raw` while the task is running. A `constant` is compiled into every
word that uses it and can't be changed afterwards.
