# Future project: outdoor plant waterer without a socket

[pico2w-plant-mqtt](../pico2w-plant-mqtt/) running on a battery and a solar
panel, outdoors. **Nothing here has been built or tested yet.** Currents and
battery times are rough estimates.

Parts are in the [list of components to buy](components-to-buy.md).

## The idea

The Pico is off most of the time. Every 30 to 60 minutes it gets power, does one
round, and its power is cut again:

1. Boot, and start the program from flash.
2. Measure the soil moisture.
3. Join WiFi, publish, and collect any watering command.
4. Water, if asked.
5. Say "done".

Commands on `plant/water` are retained, so they wait at the broker until the next
round.

## Why not leave it on

| How the Pico runs | One 3000 mAh 18650 cell lasts |
|---|---|
| WiFi and LCD always on, as now | 1 to 2 days |
| One round every 30–60 minutes | weeks to a few months |

## Cutting the power: TPL5110 or deep sleep

| | TPL5110 timer board | Deep sleep |
|---|---|---|
| What goes off | Everything connected after it | Only the Pico's main chip |
| Extra part | Yes, one | No |
| Interval | 100 ms to about 2 hours | Any |
| Code | Set one pin high when done | Registers to write and debug |

**Choice: the TPL5110**, because it's simpler. With deep sleep, the soil sensor
and the WiFi chip each need their own way to be switched off. A sensor left on at
5 mA uses 120 mAh a day.

Deep sleep support, checked in zeptoforth 1.17.2.2: the RP2350 has it, and the
`aon-timer` words can set the alarm that wakes it. There is no word to enter deep
sleep, so that means writing to the POWMAN registers. zeptoforth's `sleep` is not
deep sleep: it only waits for the next interrupt.

## Wiring

```
solar panel ─► charger ─► battery ─► TPL5110 ─┬─► Pico VSYS (pin 39)
                                     (switch) └─► pump ─► MOSFET ─► GND

Pico 3V3 OUT (pin 36) ─► soil sensor
Pico GPIO ─────────────► TPL5110 DONE
Pico GPIO ─────────────► MOSFET gate, with 10 kΩ from the gate to GND
```

- **Everything goes after the TPL5110.** A part wired straight to the battery
  stays on all the time.
- **Run the TPL5110 from the battery, not from 5 V.** At 5 V, the Pico's 3.3 V
  "done" signal may be too weak.
- **Don't plug in USB with the battery connected.** It could push current back
  into the battery. Disconnect the battery to program the Pico, or put a
  Schottky diode on the wire to VSYS.
- **VBUS (pin 40) has no power** without USB, so the pump can't use it. A 3–5 V
  pump runs straight from the battery (3.0–4.2 V), a bit more slowly, so it
  doesn't need a 5 V converter.
- **Put a 1N4007 diode across the pump**, stripe to +. Without it, the voltage
  spike when the pump stops can damage the MOSFET.
- **No LCD.** It would only use power.

If the program hangs and never says "done", the TPL5110 cuts the power briefly at
the end of the interval, which restarts the Pico. That is not a safety stop for
the pump: it could run until then.

### First test: only the battery and the Pico

A USB-C charging board takes the place of the solar charger and the TPL5110:

```
18650 in its holder        USB-C charging board          Pico 2W

red   (+) ───────────────► B+              OUT+ ──►|──► VSYS (pin 39)
black (−) ───────────────► B−              OUT− ──────► GND  (pin 38)
                           USB-C ◄── phone charger, only to recharge
```

- `►|` is a 1N5817 diode, stripe towards VSYS. It keeps the Pico's USB power out
  of the battery. Without it, take the battery out before plugging in the Pico.
- **VSYS (pin 39), not 3V3 (pin 36).** VSYS takes 1.8–5.5 V. Battery voltage on
  pin 36 could destroy the Pico.
- If nothing comes out of `OUT` the first time, plug in the board's USB for a
  moment.
- The LCD and relay don't work here: they need VBUS.
- The program must start from flash.

### With the solar panel

Never connect the panel straight to the battery: it gives 6–7 V, and a lithium
cell must not go over 4.2 V. Never connect two chargers to the battery at once.

With the battery out of its holder:

1. Wire the holder to `BAT +` and `BAT −` on the solar charger.
2. Check + and − with a multimeter. Wire colours on these plugs can be swapped.
3. Put the battery in. `BAT` should read 3.0–4.2 V.
4. Connect the panel, covered, to the `SOLAR` side. Uncover it: the charging
   light should come on.
5. Connect the TPL5110 to `BAT`, or to `OUT` / `LOAD` if the charger has it.

Take it apart in reverse. Stay nearby the first time it charges.

## Outdoors

- A waterproof box (IP65) with cable glands, in the shade. Heat is bad for
  lithium cells, and they must not be charged below 0 °C.
- Seal the electronics at the top of the soil sensor. They aren't waterproof.
- Put the panel in direct sun. Behind glass it gives much less.

## Order of work

1. **WiFi at the plant.** Do this before buying the power parts. The Pico needs
   2.4 GHz WiFi that is always on. On the home mesh it works with a fixed
   address (`fixed-ip` in `lib/wifi.fs`), tested next to the laptop. A phone
   measured -58 dBm at the plant, which should be enough. Still to do: try the
   Pico itself there.
2. **A broker that is always on**, instead of the laptop, at an address that
   doesn't change.
3. **Code:** start from flash, do one round, say "done". Joining WiFi now retries
   forever, which would empty the battery: it needs a time limit, then "done"
   anyway. A round can take 25 s to join plus 10 s of pumping.
4. Run from the battery alone and measure how long it lasts.
5. Add the solar panel, then the pump.
