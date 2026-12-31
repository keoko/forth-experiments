# Plant MQTT — soil moisture and pump over MQTT

The Pico joins your WiFi and publishes the soil moisture to an MQTT broker once
a minute:

```
plant/moisture 42
plant/adc 2497
```

With [pico2w-plant-page](../pico2w-plant-page/) a browser asks the Pico for a
page. Here the Pico sends its readings to a broker, and any number of programs
can subscribe to them: a terminal, a logger, Home Assistant. They talk to the
broker and never to the Pico.

> **Same limitation as the WiFi thermometer:** on some mesh networks the Pico
> joins but never gets an IP address. A phone hotspot works, with the broker's
> computer on it too. See the
> [WiFi thermometer README](../pico2w-wifi-thermometer/README.md).
>
> **The hotspot must be on 2.4 GHz.** A phone that is itself connected to a
> 5 GHz WiFi may put its hotspot on that same channel, where the Pico can't see
> it. Turning the phone's WiFi off fixed that here. The computer's address can
> change each time the hotspot restarts, so check `broker-ip` again.

## Circuit

The soil sensor and the I2C LCD, as in
[pico2w-soil-moisture](../pico2w-soil-moisture/README.md#circuit), and the relay
and pump, as in [pico2w-pump](../pico2w-pump/README.md#circuit). Without the
relay everything else still works.

## One-time setup

### WiFi

Install the WiFi firmware and network stack, and create `wifi-secrets.fs`, as in
[pico2w-wifi-thermometer](../pico2w-wifi-thermometer/README.md#one-time-setup).

### A broker

Any MQTT 3.1.1 broker works. To run Mosquitto on your computer (Arch Linux):

```bash
sudo pacman -S mosquitto
cd pico2w-plant-mqtt
mosquitto_passwd -c passwords plant    # asks for a password
mosquitto -c mosquitto.conf -v         # leave it running
```

The computer and the Pico must be on the same network, and a firewall on the
computer must let TCP port 1883 in.

### Tell the Pico where it is

```bash
cp pico2w-plant-mqtt/mqtt-secrets.example.fs pico2w-plant-mqtt/mqtt-secrets.fs
```

Put the broker's IPv4 address (`ip -br addr` shows your computer's), user and
password in `mqtt-secrets.fs`. The address is written with spaces instead of
dots. For a broker without logins, make the user empty: `s" "`.

`mqtt-secrets.fs` and `passwords` are in `.gitignore`. The connection isn't
encrypted, so use a password you don't use anywhere else.

## Run

Subscribe on the computer:

```bash
mosquitto_sub -h localhost -u plant -P my-password -t 'plant/#' -v
```

Then, after every boot:

```bash
make load LOAD_FILE=pico2w-plant-mqtt/plant-mqtt.fs
make repl
```

At the REPL:

```forth
start-plant-mqtt
```

The REPL stays free. `.mqtt` shows how it's going:

```
sent: 3 failed: 0 last login: accepted
```

| `last login` | Check |
|---|---|
| `no connection to the broker` | Is it running? Address right? Firewall? |
| `the broker didn't answer the login` | Is that port really MQTT without TLS? |
| `refused, check the user name and password` | `mqtt-secrets.fs` and `passwords` |

If the broker goes away, that reading counts as failed and the next one is
tried a minute later. Nothing needs restarting.

## Water the plant

Send the pump time in milliseconds to `plant/water`, **retained** (`-r`):

```bash
mosquitto_pub -h localhost -u plant -P my-password -t plant/water -r -m 2000
```

The Pico looks for a command each time it publishes, so this can take up to a
minute. It deletes the command and then runs the pump. `mosquitto_sub` shows the
deletion as an empty `plant/water`.

- **Without `-r` the command is almost always lost**: the Pico is only connected
  for about a second each minute, and the broker only keeps retained messages.
- Anything over 10 seconds is refused (`max-pump-ms` in `pump.fs`).
- To cancel a command that hasn't run yet, send an empty one: `-r -n` instead of
  `-r -m 2000`.
- There is no watchdog: if the program crashes while the pump is on, it stays
  on. Don't leave it unattended.

Try it with the pump unplugged first: the relay should click twice.

## Home Assistant

With its MQTT integration connected to the same broker, add to
`configuration.yaml`:

```yaml
mqtt:
  sensor:
    - name: "Plant moisture"
      state_topic: "plant/moisture"
      unit_of_measurement: "%"
      device_class: moisture
      expire_after: 180
```

`expire_after` marks the sensor unavailable after three minutes without a
reading.

## Files

- `plant-mqtt.fs`: the publishing task, `start-plant-mqtt`, `.mqtt`
- `mqtt-secrets.example.fs`: template for `mqtt-secrets.fs`
- `mosquitto.conf`: broker settings for trying this out
- [`../lib/mqtt.fs`](../lib/mqtt.fs): `mqtt::connect`, `mqtt::publish`, `mqtt::fetch`, `mqtt::disconnect`
- [`../lib/mqtt-packet.fs`](../lib/mqtt-packet.fs): builds the packets
- [`../lib/wifi.fs`](../lib/wifi.fs): joining WiFi

## How it works

### One reading, one connection

Every minute the Pico connects, logs in, publishes both values, and
disconnects:

```
Pico                          broker
 │── CONNECT (user, password) ──►│
 │◄── CONNACK (0 = accepted) ────│
 │── PUBLISH plant/moisture 42 ─►│
 │── PUBLISH plant/adc 2497 ────►│
 │── SUBSCRIBE plant/water ─────►│
 │◄── a waiting command, if any ─│
 │── DISCONNECT ────────────────►│
```

Staying connected would mean sending keep-alive pings and noticing when the
connection drops. For one reading a minute, starting fresh is simpler.

### Retained, QoS 0

- **Retained:** the broker keeps the last value of each topic, so a new
  subscriber sees the moisture right away instead of waiting up to a minute.
- **QoS 0:** the broker doesn't confirm each message. A lost reading is replaced
  by the next one. `sent` therefore means "logged in and sent", not "confirmed".

### A packet, byte by byte

`s" plant/moisture" s" 42" true publish-packet` builds:

| Bytes | Meaning |
|---|---|
| `31` | PUBLISH, retained |
| `12` | 18 bytes follow |
| `00 0e` | the topic is 14 bytes long |
| `plant/moisture` | the topic |
| `42` | the message: the rest of the packet, as text |

The length byte only goes up to 127. MQTT has a longer form that
`mqtt-packet.fs` doesn't implement; a packet that is too long raises
`x-packet-too-long`.

### Why not zeptoforth's own client

zeptoforth includes one (`extra/rp_common/net/net_mqtt.fs`). It didn't fit here:

- It takes a semaphore to publish and doesn't give it back when it can't
  connect, so the next publish waits forever.
- Each publish leaves a value on the stack, which adds up in a loop.
- It can't send retained messages, or receive any.
- It needs a zeptoIP endpoint handler, and `lib/wifi.fs` starts the network
  without one, for the HTTP server.
