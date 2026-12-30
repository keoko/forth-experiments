# Pump — a small water pump switched by a relay

Switches a small 3–5 V DC water pump on and off from the REPL, through a relay
module on GP16. This is the actuator half of an automatic plant waterer. The
sensor half is [pico2w-soil-moisture](../pico2w-soil-moisture/).

## Why a relay

A GPIO pin gives 3.3 V and a few milliamps, but the pump wants 5 V and
100–200 mA, with a bigger surge as it starts. So the Pico only drives the
relay module's input. The relay is a switch worked by a small electromagnet,
and its contacts carry the pump current. The pump circuit never touches a GPIO
pin.

The relay module's screw terminals:

| Terminal | Meaning |
|----------|---------|
| COM | Common: the switch's moving contact |
| NO | Normally open: connected to COM only while the relay is on |
| NC | Normally closed: connected to COM while the relay is off (not used) |

Using NO means the pump is off whenever the relay is off, including while the
Pico boots, reboots, or is unplugged.

## Circuit

VBUS (5 V from USB) feeds the relay module, the pump, and the I2C LCD if it's
connected. Run a jumper from pin 40 to the breadboard's + rail and from a GND
pin to the − rail, then take everything from the rails.

```
Relay module      →  Pico 2W
───────────────────────────────────
VCC               →  + rail (VBUS, pin 40)
GND               →  − rail (GND)
IN                →  GP16 (pin 21)

Pump circuit
───────────────────────────────────
+ rail (VBUS)     →  relay COM
relay NO          →  pump + (red wire)
pump − (black)    →  − rail (GND)
```

```
 + rail ──── COM ╲              ┌────────┐
                  ╲─ NO ────────┤+  pump │
                                │       −├──── − rail
                                └────────┘
```

> **Put the pump in water before running it.** Small submersible pumps are
> cooled and lubricated by the water. Running dry for long damages them.
>
> **Keep the tube's outlet above the reservoir's water level.** If the outlet
> hangs lower, the tube becomes a siphon: water keeps flowing after the pump
> stops, until the reservoir is empty.
>
> **The Pico resets when the pump starts?** The pump's start-up surge is
> pulling VBUS down. Add a 470 µF capacitor or bigger across the + and − rails
> (long leg to +), or power the pump circuit (COM and pump −) from a separate
> 5 V supply. The relay keeps the two circuits apart, so the pump supply's
> ground doesn't need to connect to the Pico.
>
> **Optional diode:** a 1N4007 or similar across the pump terminals (stripe to
> +) absorbs the voltage spike the motor makes when it switches off, which
> keeps the relay contacts from sparking.

## Files

- `pump.fs`: `pump-on`, `pump-off`, `pump?`, `pump-for`

## Dependencies

- zeptoforth 1.17.2.2 (submodule at `../deps/zeptoforth/`), flashed as described in
  the [root README](../README.md#flash-zeptoforth)

## Run

From the repository root:

```bash
make load LOAD_FILE=pico2w-pump/pump.fs
make repl
```

### Test the relay first, with the pump unplugged

Loading the file switches the relay off. At the REPL:

```forth
pump-on      \ relay clicks, its LED lights
pump? .      \ -1 (true)
pump-off     \ relay clicks again, LED off
```

Many modules have two LEDs: one is always lit (power) and the other lights only
while the relay is on. On the module tested here they're red and green.

If the relay never clicks, `active-low?` in `pump.fs` may not match your module.

#### Which trigger type

`pump.fs` is set for the module tested here, a "high level trigger" type. To
check yours, keep the pump disconnected:

1. Unplug the USB cable and take the IN wire off GP16. Leave VCC and GND.
2. Plug it back in and touch the free end of the IN wire to GND, then to 3V3
   (pin 36). Not to VBUS.

| Relay clicks when IN touches | Type | `active-low?` |
|---|---|---|
| 3V3 | High level trigger | `false` (the default here) |
| GND | Low level trigger | `true` |
| Neither | Check VCC and GND | |

Unplug the USB cable again before putting IN back on GP16, then load `pump.fs`.
Some modules have a jumper marked H / L to pick the trigger level.

`pump-on` has no time limit, so only use it for this test. With the pump
connected, use `pump-for`.

### Then with the pump in water

```forth
2000 pump-for    \ run for 2 s, then stop
```

`pump-for` blocks the REPL while the pump runs, and refuses anything over
`max-pump-ms` (10 s), so a typo like `20000` can't flood the pot. To measure
your pump's flow, run it for 10 s into a measuring jug.

> **Emergency stop:** you can't type `pump-off` while `pump-for` is running.
> Press `Ctrl-C` in the REPL, or run `make reboot` from the shell: the Pico
> reboots and the relay switches off. Load `pump.fs` again afterwards.
>
> The reboot drops the USB connection, so `screen` closes too. If the terminal
> then doesn't show what you type, type `reset` and press Enter.

From the shell, without opening the REPL:

```bash
make send CMD='1000 pump-for'
```

## How it works

### Trigger level and 3.3 V

A high-level module, like the one tested here, turns on when IN is driven high,
and 3.3 V is enough for it. `pump-on` drives the pin high and `pump-off` drives
it low.

Many other relay modules turn on when IN is pulled to GND. Inside,
IN connects to an LED (or an optocoupler's LED) whose other side goes to
VCC, 5 V here, through a resistor. Pulling IN low lets current flow and the
relay closes.

To switch it off, IN has to rise close to 5 V. A GPIO driven high only gives
3.3 V, and the remaining 1.7 V across the LED can be enough to keep the relay
on. So for those, `pump-off` doesn't drive the pin at all:

| Word | Low-level trigger (`active-low?` true) | High-level trigger |
|---|---|---|
| `pump-on` | Output, driven low | Output, driven high |
| `pump-off` | Input, no pull-up or pull-down: the module pulls IN up | Output, driven low |

`pump?` returns a variable that `pump-on` and `pump-off` set. It can't read the
pin instead: zeptoforth's `output-pin` turns the pin's input off, so `pin@`
doesn't show the real level while the pump is on. It tells you what was last
asked for, not whether the relay really switched.

When a low-level module's IN floats, the Pico pin sits at roughly 3.5–4 V. That's fine because the
RP2350's digital pins are 5 V tolerant while the chip is powered. GP16 isn't
one of the ADC pins, which aren't.

After a reboot, every GPIO is an input with no output driven, so a low-level
module switches off by itself, and a high-level one is held off by the pin's
default pull-down. Either way the pump stops if the Pico reboots mid-run.

**A crash without a reboot doesn't stop it.** zeptoforth ends the task that
crashed, but the pin keeps its last state, so the pump keeps running. Before
leaving this to water plants unattended, add a watchdog that reboots the Pico
when the program stops responding.

### The range check

```forth
dup 0<  over max-pump-ms >  or
```

This is true when the time is negative **or** above `max-pump-ms`. `dup` and
`over` keep a copy of the time for each comparison, so it's still on the stack
for `ms` afterwards.

Standard Forth has `within ( n lo hi -- flag )` for this. zeptoforth only
defines it in its `compat` module, which you'd have to `compat import` first.
Two comparisons are just as short.

## Ideas from Flaura

[Flaura](https://github.com/FlauraPlantPot/Flaura) is an open-source, 3D-printed
smart plant pot built around an ESP32, by the maker of the soil sensor video linked in
[pico2w-soil-moisture](../pico2w-soil-moisture/README.md#troubleshooting). The
printable parts are on [Thingiverse](https://www.thingiverse.com/thing:4921885).
Its pump is an XYT SP130-XH diaphragm pump, switched by a MOSFET. That type sits
outside the water and is slower than a submersible, so small doses are easier to
control.

Things its
[Arduino sketch](https://github.com/FlauraPlantPot/Flaura/blob/HEAD/Flaura_Blynk.ino)
does that could be useful here (none of them are implemented yet):

| Idea | How Flaura does it | Here |
|------|--------------------|------|
| Water in ml, not ms | Pumps for a measured minute, then `time = 60000 × ml / flow` | A `pump-ml` word on top of `pump-for` |
| Water only when dry | Starts the pump at or below a threshold, 25 % by default | Compare `percent` with a threshold |
| Small doses | 20 ml by default, then sleeps 24 minutes before measuring again | Wait between doses so the water can soak in |
| Never run dry | Skips watering if the tank is below 10 % | Needs a water level sensor |
| Stop button | A button cancels the pump mid-run | Check a button inside `pump-for` |
| Sensor off when idle | Powers the soil sensor from a GPIO, only while measuring | Saves power; needs a short wait before reading |
| Overall time limit | Goes to sleep after 2 minutes if anything hangs | The watchdog mentioned above |
| Gentle start | Ramps the pump up with PWM | Needs a MOSFET: a relay can't do PWM |

Flaura's code is licensed under AGPL-3.0, so reuse the ideas rather than copying
the code, unless this project adopts a compatible licence. The sketch is an
unfinished version tied to the Blynk app.

### Plantidote

[Plantidote](https://github.com/MikeBailleul/plantidote-smart-flower-pot) is a
redesign based on Flaura, with its own circuit board and 3D-printed parts that are easier to
make waterproof. It works with Home Assistant (through ESPHome) or Blynk, and has full
build instructions and a parts list. Useful for this project:

- **Pump:** a 3.7 V diaphragm pump, which sits outside the water. The parts list
  says to look for two visible diaphragms, which means it's suitable for water.
- **Pump driver:** an IRLZ44N logic-level MOSFET with a 1N4007 diode, instead of
  a relay. Not the similarly named IRFZ44N.
- **Watering ring:** a loop of tube that spreads the water around the plant,
  instead of a single outlet.
- **Battery:** an 18650 cell with built-in protection, for the future battery
  experiment.

The repository doesn't state a licence on GitHub, so treat it as a reference and
ask the author before copying anything.
