# Components to buy

Parts that future experiments may need. Nothing here is ordered. Check voltages
and current ratings on the product page before buying.

Links and prices come from a search on 1 January 2027 and may be out of date. None of
these products have been tried.

## Pump (next)

For [pico2w-pump](../pico2w-pump/).

- [ ] **Water pump**, 3–5 V DC, about 100–200 mA. Submersible (must stay under
      water) or diaphragm (sits outside it, slower, easier to dose). Check that
      it's for water, not only air.
      [RUNCCI-YUN, 3 submersible pumps with 3 m of tube](https://www.amazon.es/dp/B08BZBN29C), about €9.
      Cheap and not meant for long-term use, so spares are handy.
- [ ] **Tubing** that fits the pump's outlet (included with the pumps above)
- [ ] **Capacitor**, 470 µF or more, 10 V or more: in case the Pico restarts when
      the pump starts
- [ ] **Diode 1N4007**: protects the relay contacts (optional)

## Outdoor plant waterer

For the [outdoor plant waterer](outdoor-plant-waterer.md). Get WiFi working at
the plant before buying these.

- [ ] **TPL5110 timer board**, with the switch transistor included (such as
      Adafruit's), for about 500 mA plus the pump's current.
      [Adafruit TPL5110](https://www.amazon.es/dp/B06XWTHJ5N)
- [ ] **18650 lithium cell**, one, 3000–3500 mAh, *protected*: Keeppower P1835J.
      [BatteryBro](https://batterybro.es/), about €13 plus delivery,
      [Nloop Store](https://www.nloop-store.com/bateria-de-litio-keeppower-18650-3-7v-3500mah-li-ion-con-proteccion.html),
      about €18, or [NKON](https://www.nkon.nl/en/merkengids/li-ion), about €10
      (delivery to Spain not confirmed). No good one found on amazon.es.
- [ ] **Holder for one 18650**, with wires. Protected cells are about 70 mm long, not
      65 mm: check that it fits. Not a holder for two or more, which may double the
      voltage. [GTIWUNG, 10 holders and 15 USB-C charging boards](https://www.amazon.es/dp/B0CSJR4CYJ),
      about €9 (length not confirmed). The boards charge from USB, not from a panel.
- [ ] **Multimeter**, to check + and − before connecting anything
- [ ] **Solar panel**, 6 V, 2 W or more. [2 W](https://www.amazon.es/dp/B097YRYNL7), about €12, or
      [3 W](https://www.amazon.es/dp/B0G4183X84), about €15
- [ ] **Solar charger board** for one lithium cell (CN3791 type), matching the
      panel's voltage: the 6 V version. [Uadme](https://www.amazon.es/dp/B0CW9V7WW6) or
      [RAKSTORE](https://www.amazon.es/dp/B0C3YTB32D), about €8
- [ ] **MOSFET IRLZ44N**, instead of the relay. [Pack of 12](https://www.amazon.es/dp/B0H335D1SQ).
      Not the IRFZ44N, which needs a higher voltage than the Pico gives. Many
      ready-made MOSFET modules have the same problem.
- [ ] **10 kΩ resistor**, from the MOSFET's gate to GND: keeps the pump off while the
      Pico boots
- [ ] **Diode 1N4007** across the pump. Needed with a MOSFET, not optional.
- [ ] **Schottky diode** (1N5817): keeps USB power out of the battery
- [ ] **Waterproof box**, IP65, with cable glands
- [ ] Maybe: a **2.4 GHz access point**, if the home WiFi doesn't work with the Pico
- [ ] Maybe: a **Raspberry Pi** or similar, as an always-on broker

## Portable Pico

For a future project that runs from a battery and is recharged over USB. Not for
the outdoor plant waterer: this isn't a solar charger.

- [ ] **[Pimoroni LiPo SHIM for Pico](https://shop.pimoroni.com/en-eu/products/pico-lipo-shim)**:
      a small board soldered onto the Pico's pins. The Pico's USB charges the
      battery. It has an on/off button, power and charging lights, and protects
      the battery from being drained too far.
- [ ] **LiPo battery**, one cell (3.7 V), with a JST-PH plug. Pimoroni's own should
      plug straight in. With others, check + and − first: some are swapped.

Before buying the SHIM:

- The listings found mention the Pico and Pico W, not the **Pico 2 W**. The pins
  are in the same places, so it should fit, but ask Pimoroni.
- It charges at 215 mA: about 17 hours for 3500 mAh, so a smaller battery suits
  it better.
- Not known: how much it draws when idle, and whether it switches on by itself
  when power returns or needs its button pressed.

## Extra sensors

- [ ] **BH1750**: light in lux, on the same I2C wires as the LCD
- [ ] **BME280 or SHT31**: air temperature and humidity, also I2C
- [ ] **Float switch or ultrasonic sensor**: water left in the tank, so the pump
      never runs dry
