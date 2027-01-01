# Components to buy

Parts that future experiments may need. Nothing here is ordered. Check voltages
and current ratings on the product page before buying.

## Pump (next)

For [pico2w-pump](../pico2w-pump/).

- [ ] **Water pump**, 3–5 V DC, about 100–200 mA. Submersible (must stay under
      water) or diaphragm (sits outside it, slower, easier to dose). Check that
      it's for water, not only air.
- [ ] **Tubing** that fits the pump's outlet
- [ ] **Capacitor**, 470 µF or more, 10 V or more: in case the Pico restarts when
      the pump starts
- [ ] **Diode 1N4007**: protects the relay contacts (optional)

## Outdoor plant waterer

For the [outdoor plant waterer](outdoor-plant-waterer.md). Get WiFi working at
the plant before buying these.

- [ ] **TPL5110 timer board**, with the switch transistor included (such as
      Adafruit's), for about 500 mA plus the pump's current
- [ ] **18650 lithium cell** with built-in protection, known brand, and a holder
- [ ] **Solar panel**, 5–6 V, 2 W or more
- [ ] **Solar charger board** for one lithium cell (CN3791 type), matching the
      panel's voltage
- [ ] **5 V boost converter**, for the pump's current including its start-up surge
- [ ] **MOSFET module** that switches fully on at 3.3 V, instead of the relay
- [ ] **Schottky diode** (1N5817): keeps USB power out of the battery
- [ ] **Waterproof box**, IP65, with cable glands
- [ ] Maybe: a **2.4 GHz access point**, if the home WiFi doesn't work with the Pico
- [ ] Maybe: a **Raspberry Pi** or similar, as an always-on broker

## Extra sensors

- [ ] **BH1750**: light in lux, on the same I2C wires as the LCD
- [ ] **BME280 or SHT31**: air temperature and humidity, also I2C
- [ ] **Float switch or ultrasonic sensor**: water left in the tank, so the pump
      never runs dry
