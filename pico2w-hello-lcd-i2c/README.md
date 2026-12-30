# Hello, LCD over I2C! — LCD1602 with a PCF8574 backpack

Displays "hello world," / "zeptoforth!" on a 16×2 LCD1602 that has a PCF8574
I2C backpack, connected to a Raspberry Pi Pico 2W (RP2350). It is the same
display as [`pico2w-hello-lcd`](../pico2w-hello-lcd/README.md), but it uses
4 wires instead of 10.

## The backpack

The PCF8574 is an 8-bit I/O expander: the Pico sends it one byte over I2C and
it sets 8 output pins, which are wired to the LCD:

| PCF8574 bit | LCD pin |
|-------------|---------|
| P0 | RS |
| P1 | RW |
| P2 | E |
| P3 | Backlight (through a transistor) |
| P4–P7 | D4–D7 |

The LCD still runs in 4-bit mode, exactly like `lib/lcd.fs`. The difference is
that every change to E, RS, or D4–D7 is an I2C write of a whole byte.

The 4 header pins on the backpack:

| Pin | Function |
|-----|----------|
| GND | Ground |
| VCC | Power (5 V) |
| SDA | I2C data |
| SCL | I2C clock |

## Circuit

```
Backpack  →  Pico 2W
──────────────────────────────
GND       →  Pin 38  (GND)
VCC       →  Pin 40  (VBUS, 5 V)
SDA       →  GP4     (pin 6)
SCL       →  GP5     (pin 7)
```

GP4 and GP5 are the I2C0 SDA/SCL pair. If you use other pins, they must be an
SDA/SCL pair on the same I2C block. Change `sda-pin`, `scl-pin`, and `lcd-i2c`
(0 or 1) to match.

> **Power:** Like the bare module, the LCD needs 5 V for readable contrast, so
> VCC goes to VBUS.
>
> **5 V on SDA/SCL:** Most backpacks have 4.7 kΩ pull-up resistors from SDA and
> SCL to VCC, so the bus idles at 5 V. The RP2350's digital GPIOs are 5 V
> tolerant while the chip is powered, so GP4/GP5 are fine. This is not true for
> the original Pico/Pico W (RP2040). On those, remove the pull-ups or use a
> level shifter.
>
> **Contrast:** Use the blue potentiometer on the backpack. A brand-new module
> often shows nothing until you turn it.

## Files

- `hello-lcd-i2c.fs`: defines `scan-i2c` and `hello`
- [`../deps/zeptoforth/extra/rp_common/lcd1602_pcf8574.fs`](../deps/zeptoforth/extra/rp_common/lcd1602_pcf8574.fs):
  zeptoforth's PCF8574 LCD driver, pulled in with `#include`

## Dependencies

- zeptoforth 1.17.2.2 (submodule at `../deps/zeptoforth/`), flashed as described in
  the [root README](../README.md#flash-zeptoforth)
- The PCF8574 driver from zeptoforth's `extra/` directory. `make load` uploads
  it with the experiment, so there's nothing to install separately.

## Run

From the repository root:

```bash
make load LOAD_FILE=pico2w-hello-lcd-i2c/hello-lcd-i2c.fs
make repl
```

At the REPL, first check that the backpack answers:

```forth
scan-i2c
```

```
found $27
```

If it reports `$3F` instead (PCF8574**A** chips), tell the program before
running `hello`:

```forth
$3F to lcd-addr
```

Then:

```forth
hello
```

The display should show:

```
hello world,
zeptoforth!
```

Once `hello` has run, `lcd` is a ready display object and you can try the
driver's other methods from the REPL:

```forth
lcd clear
0 0 s" testing" lcd put-text
false lcd backlight!
true lcd backlight!
true lcd blink!
```

### Using the I2C LCD in other experiments

[`../lib/lcd-i2c.fs`](../lib/lcd-i2c.fs) has the same words as the parallel
driver `lib/lcd.fs`: `init-lcd`, `lcd-clear`, `goto`, `lcd-print`, and
`lcd-clear-row`. To move an experiment such as `pico2w-thermometer` to the I2C
display, change its first line from

```forth
#include ../lib/lcd.fs
```

to

```forth
#include ../lib/lcd-i2c.fs
```

The lib uses GP4/GP5 on I2C0 and address `$27`. Edit the constants at the top
of `lib/lcd-i2c.fs` if your wiring or backpack differs. `init-lcd` takes about
1.1 s because the driver waits for the LCD to power up.

### Troubleshooting

| What you see | Likely cause |
|---|---|
| `scan-i2c` finds nothing | SDA/SCL swapped or loose, no shared ground, or VCC not connected |
| `I2C target address not acknowledged` from `hello` | Wrong address: run `scan-i2c` and set `lcd-addr` |
| Backlight on, row of solid blocks | I2C works but the LCD isn't initialised yet. Run `hello`. |
| Backlight on, nothing visible | Contrast: turn the potentiometer on the backpack |
| No backlight at all | The jumper on the backpack's 2 "LED" pins is missing |

## How it works

| Step | Word | What it does |
|------|------|--------------|
| Find the device | `scan-i2c` | Tries a 1-byte read at every address from `$08` to `$77` and prints the ones that answer |
| Build the object | `init-object` | Turns the `lcd` buffer (reserved with `class-size buffer:`) into a `<lcd1602-pcf8574>` and calls its constructor. The constructor sets up I2C0 on GP4/GP5 and runs the HD44780 4-bit init sequence. |
| Backlight | `backlight!` | The driver starts with bit P3 low, so the backlight starts off |
| Print | `put-text` | Sets the cursor, then sends each character as two nibbles |

zeptoforth drivers like this one are classes from its `oo` module. Each
display is an object, which is why every call ends in `lcd`. The words come
from the `lcd1602-pcf8574` module, so the file `import`s it, together with
`oo` (for `class-size` / `init-object`) and `i2c` (for the scan).
