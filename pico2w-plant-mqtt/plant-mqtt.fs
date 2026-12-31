\ Publish the soil moisture to an MQTT broker over WiFi, and run the pump on command
\ Needs the CYW43 driver and zeptoIP in flash: run `make cyw43-fw` and `make net` once
\ Needs ../pico2w-wifi-thermometer/wifi-secrets.fs, and mqtt-secrets.fs next to
\ this file: copy mqtt-secrets.example.fs and edit it

#include ../pico2w-soil-moisture/soil-moisture.fs
#include ../pico2w-pump/pump.fs
#include ../lib/wifi.fs
#include ../lib/mqtt.fs
#include ../pico2w-wifi-thermometer/wifi-secrets.fs
#include mqtt-secrets.fs

: wifi-hostname ( -- c-addr u ) s" pico.local" ;
60000 constant publish-ms    \ time between readings sent to the broker

variable sent                \ readings published since loading
variable failed              \ attempts that didn't reach the broker
0 sent !  0 failed !
variable water-ms            \ pump time asked for, 0 = none
0 water-ms !

: number>string ( u -- c-addr u ) 0 <# #s #> ;

\ Pick up a watering command: a retained message with the pump time in ms.
\ Delete it from the broker first, and only water if that worked, so one
\ command can't water the plant again every minute
: fetch-command ( -- )
  s" plant/water" mqtt::fetch { D: command }
  command nip 0= if exit then
  s" plant/water" 0 0 true mqtt::publish
  command parse-integer mqtt::connected? and if water-ms ! else drop then
;

\ Both values are retained: a new subscriber gets the latest one right away
: publish-reading ( -- ok? )
  broker-ip broker-port s" pico-plant" broker-user broker-pass mqtt::connect
  dup if
    s" plant/moisture" percent @ number>string true mqtt::publish
    s" plant/adc" raw @ number>string true mqtt::publish
    fetch-command
    mqtt::disconnect
  then
;

\ Publish once and count the result.  An exception must not end the task, or
\ the readings would stop for good
: publish-once ( -- )
  ['] publish-reading try if false then
  if sent else failed then 1 swap +!
;

\ pump-for refuses anything over max-pump-ms (10 s)
: water ( -- ) water-ms @  0 water-ms !  ?dup if pump-for then ;

: publish-loop ( -- ) begin publish-once water publish-ms ms again ;

\ Type this at the REPL to see how it's going
: .mqtt ( -- )
  cr ." sent: " sent @ . ." failed: " failed @ .
  ." last login: " mqtt::.status
;

: start-plant-mqtt ( -- )
  start-moisture
  cr ." Joining WiFi..."
  wifi-ssid wifi-pass wifi-hostname wifi-power-mode wifi-join::init-wifi-pm
  0 ['] publish-loop 1024 512 1024 spawn
  c" plant-mqtt" over task-name!  run
  cr ." Publishing plant/moisture and plant/adc. Type .mqtt to check"
;
