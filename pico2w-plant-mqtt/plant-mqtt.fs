\ Publish the soil moisture to an MQTT broker over WiFi
\ Needs the CYW43 driver and zeptoIP in flash: run `make cyw43-fw` and `make net` once
\ Needs ../pico2w-wifi-thermometer/wifi-secrets.fs, and mqtt-secrets.fs next to
\ this file: copy mqtt-secrets.example.fs and edit it

#include ../pico2w-soil-moisture/soil-moisture.fs
#include ../lib/wifi.fs
#include ../lib/mqtt.fs
#include ../pico2w-wifi-thermometer/wifi-secrets.fs
#include mqtt-secrets.fs

: wifi-hostname ( -- c-addr u ) s" pico.local" ;
60000 constant publish-ms    \ time between readings sent to the broker

variable sent                \ readings published since loading
variable failed              \ attempts that didn't reach the broker
0 sent !  0 failed !

: number>string ( u -- c-addr u ) 0 <# #s #> ;

\ Both values are retained: a new subscriber gets the latest one right away
: publish-reading ( -- ok? )
  broker-ip broker-port s" pico-plant" broker-user broker-pass mqtt::connect
  dup if
    s" plant/moisture" percent @ number>string true mqtt::publish
    s" plant/adc" raw @ number>string true mqtt::publish
    mqtt::disconnect
  then
;

\ Publish once and count the result.  An exception must not end the task, or
\ the readings would stop for good
: publish-once ( -- )
  ['] publish-reading try if false then
  if sent else failed then 1 swap +!
;

: publish-loop ( -- ) begin publish-once publish-ms ms again ;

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
