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

**Choice: the TPL5110**, because it's simpler. With deep sleep, the soil sensor,
the WiFi chip and the pump's converter each need their own way to be switched
off. A sensor left on at 5 mA uses 120 mAh a day.

Deep sleep support, checked in zeptoforth 1.17.2.2: the RP2350 has it, and the
`aon-timer` words can set the alarm that wakes it. There is no word to enter deep
sleep, so that means writing to the POWMAN registers. zeptoforth's `sleep` is not
deep sleep: it only waits for the next interrupt.

## Wiring

```
solar panel ─► charger ─► battery ─► TPL5110 ─┬─► Pico VSYS (pin 39)
                                     (switch) └─► 5 V converter ─► MOSFET ─► pump

Pico 3V3 OUT (pin 36) ─► soil sensor
Pico GPIO ─────────────► TPL5110 DONE
```

- **Everything goes after the TPL5110.** A part wired straight to the battery
  stays on all the time.
- **Run the TPL5110 from the battery, not from 5 V.** At 5 V, the Pico's 3.3 V
  "done" signal may be too weak.
- **Don't plug in USB with the battery connected.** It could push current back
  into the battery. Disconnect the battery to program the Pico, or put a
  Schottky diode on the wire to VSYS.
- **VBUS (pin 40) has no power** without USB, so the pump can't use it.
- **No LCD.** It would only use power.

If the program hangs and never says "done", the TPL5110 cuts the power briefly at
the end of the interval, which restarts the Pico. That is not a safety stop for
the pump: it could run until then.

## Outdoors

- A waterproof box (IP65) with cable glands, in the shade. Heat is bad for
  lithium cells, and they must not be charged below 0 °C.
- Seal the electronics at the top of the soil sensor. They aren't waterproof.
- Put the panel in direct sun. Behind glass it gives much less.

## Order of work

1. **WiFi at the plant.** Do this before buying the power parts. The Pico needs
   2.4 GHz WiFi that is always on. It has only worked on a phone hotspot: on the
   home mesh it never gets an address. Try a fixed address first, then a
   separate 2.4 GHz access point.
2. **A broker that is always on**, instead of the laptop, at an address that
   doesn't change.
3. **Code:** start from flash, do one round, say "done". Joining WiFi now retries
   forever, which would empty the battery: it needs a time limit, then "done"
   anyway. A round can take 25 s to join plus 10 s of pumping.
4. Run from the battery alone and measure how long it lasts.
5. Add the solar panel, then the pump.
