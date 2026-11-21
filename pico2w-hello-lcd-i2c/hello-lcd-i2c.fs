\ Hello, LCD! over I2C — LCD1602 with a PCF8574 backpack
\ Wiring: see pico2w-hello-lcd-i2c/README.md

#include ../deps/zeptoforth/extra/rp_common/lcd1602_pcf8574.fs

oo import
i2c import
lcd1602-pcf8574 import

4 constant sda-pin    \ GP4, physical pin 6
5 constant scl-pin    \ GP5, physical pin 7
0 constant lcd-i2c    \ GP4/GP5 belong to I2C0

\ PCF8574 backpacks answer at $27 (PCF8574T) or $3F (PCF8574AT).
\ Run scan-i2c if unsure, then e.g.  $3F to lcd-addr  before hello.
$27 value lcd-addr

<lcd1602-pcf8574> class-size buffer: lcd
1 buffer: scan-byte

\ Ask every 7-bit address for one byte and print the ones that answer.
\ Reading is harmless: no device on the bus changes state.
\ Reserved addresses make i2c-target-addr! raise, so they count as "no answer".
: scan-i2c ( -- )
  lcd-i2c sda-pin i2c-pin  lcd-i2c scl-pin i2c-pin
  lcd-i2c master-i2c  lcd-i2c 7-bit-i2c-addr
  lcd-i2c enable-i2c
  0 { found }
  $78 $08 do
    \ The quotation leaves the address on the stack either way (an exception
    \ restores the stack), so nip drops it — the same pattern as the driver.
    i [: dup lcd-i2c i2c-target-addr!
         scan-byte 1 lcd-i2c i2c-stop> drop ;] try nip
    0= if ." found $" i h.2 cr  found 1+ to found then
  loop
  found 0= if ." no I2C devices found - check wiring and power" cr then
;

: hello ( -- )
  sda-pin scl-pin 16 2 false lcd-addr lcd-i2c
  <lcd1602-pcf8574> lcd init-object
  true lcd backlight!          \ the driver starts with the backlight off
  0 0 s" hello world,"  lcd put-text
  1 0 s" zeptoforth!"   lcd put-text
;
