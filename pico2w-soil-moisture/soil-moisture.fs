\ Capacitive soil moisture sensor (analog v1.2 / v2.0) on the ADC, on the LCD
\ Wiring: see pico2w-soil-moisture/README.md

#include ../lib/lcd-i2c.fs

adc import
task import

26 constant sensor-pin       \ GP26, physical pin 31 — ADC channel 0
16 constant samples          \ readings averaged per update, to smooth out noise
1000 constant update-ms
250 constant settle-ms       \ wait after the discarded first reading

\ Calibration: the reading in dry air and with the probe in a glass of water.
\ More water means a LOWER reading. Measure yours with calibrate-dry and
\ calibrate-wet, then put the numbers here so they survive a reload.
\ These are for the V2.0.0 (HW-390) board; the v1.2 board measured 2717 / 1103.
3385 value dry-raw
1271 value wet-raw

variable raw                 \ latest averaged ADC reading, 0-4095
variable percent             \ latest moisture, 0 (dry-raw) to 100 (wet-raw)
variable moisture-task

\ Average several readings of the sensor
: read-raw ( -- u )
  sensor-pin pin-adc-chan { chan }
  0  samples 0 ?do chan default-adc adc@ + loop  samples /
;

\ The first reading after switching the pin to the ADC is far too low, so
\ throw it away and let things settle
: init-sensor ( -- )
  default-adc sensor-pin adc-pin
  read-raw drop  settle-ms ms
;

\ Straight line from dry-raw (0 %) to wet-raw (100 %), clamped to 0-100
: raw>percent ( u -- n )
  dry-raw swap - 100 *  dry-raw wet-raw - 1 max  /
  0 max 100 min
;

: update ( -- ) read-raw dup raw !  raw>percent percent ! ;

\ Run with the probe dry in the air, then wet in water (up to the line)
: calibrate-dry ( -- ) init-sensor read-raw dup to dry-raw ." dry-raw = " . cr ;
: calibrate-wet ( -- ) init-sensor read-raw dup to wet-raw ." wet-raw = " . cr ;

: show-moisture ( -- )
  0 lcd-clear-row
  0 0 s" moisture:" lcd-print
  0 10 percent @ 0 <# [char] % hold #s #> lcd-print
  1 lcd-clear-row
  1 0 s" adc:" lcd-print
  1 10 raw @ 0 <# #s #> lcd-print
;

: moisture-loop ( -- )
  begin
    update
    show-moisture
    update-ms ms
  again
;

: start-moisture ( -- )
  init-sensor
  init-lcd
  0 ['] moisture-loop 256 256 512 spawn
  dup moisture-task !
  run
;
