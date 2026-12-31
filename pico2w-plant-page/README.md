# Plant page — soil moisture on a web page

Combines [pico2w-soil-moisture](../pico2w-soil-moisture/) and
[pico2w-wifi-thermometer](../pico2w-wifi-thermometer/): the Pico joins your WiFi
and serves a page with the soil moisture. Open `http://pico.local/` on any device
on the same network:

```
Fine
Soil moisture: 42%
[========            ]
ADC reading: 2497
```

The page refreshes itself every 5 seconds. The LCD shows the moisture too.

> **Same limitation as the WiFi thermometer:** on some mesh networks the Pico
> joins but never gets an IP address. A phone hotspot works. See the
> [WiFi thermometer README](../pico2w-wifi-thermometer/README.md).

## Circuit

The soil sensor and the I2C LCD, as in
[pico2w-soil-moisture](../pico2w-soil-moisture/README.md#circuit).

## One-time setup

Install the WiFi firmware and network stack, and create `wifi-secrets.fs`, as in
[pico2w-wifi-thermometer](../pico2w-wifi-thermometer/README.md#one-time-setup).
Both projects use the same `wifi-secrets.fs`. Repeat `make cyw43-fw` and
`make net` after flashing a new zeptoforth version.

## Run

After every boot:

```bash
make load LOAD_FILE=pico2w-plant-page/plant-page.fs
make repl
```

At the REPL:

```forth
start-plant-page
```

If `pico.local` doesn't resolve, use the IPv4 address it prints. For connection
problems, see the
[WiFi thermometer README](../pico2w-wifi-thermometer/README.md#run).

## Files

- `plant-page.fs`: the page and `start-plant-page`
- [`../pico2w-soil-moisture/soil-moisture.fs`](../pico2w-soil-moisture/soil-moisture.fs): sensor, calibration, LCD task
- [`../lib/wifi.fs`](../lib/wifi.fs): joining WiFi and the HTTP server, shared with the WiFi thermometer

## Adjust it to your plant

`dry-below` (30) and `wet-above` (70) are only starting points. Note the
percentage just after watering, and again when the plant needs water, then
change the two constants in `plant-page.fs`.
