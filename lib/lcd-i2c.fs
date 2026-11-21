\ LCD1602 with a PCF8574 I2C backpack, using the same words as lib/lcd.fs:
\   init-lcd  lcd-clear  goto  lcd-print  lcd-clear-row
\ Switch an experiment from the parallel LCD by changing its include to
\   #include ../lib/lcd-i2c.fs
\ Wiring: see pico2w-hello-lcd-i2c/README.md

#include ../deps/zeptoforth/extra/rp_common/lcd1602_pcf8574.fs

begin-module i2c-lcd

  \ Imports made inside a module end with it, so the driver's short method
  \ names (clear, home, display!, ...) don't leak into the experiments.
  oo import
  lcd1602-pcf8574 import

  begin-module i2c-lcd-internal
    4 constant sda-pin    \ GP4, physical pin 6
    5 constant scl-pin    \ GP5, physical pin 7
    0 constant i2c-bus    \ GP4/GP5 belong to I2C0
    $27 constant addr     \ PCF8574T; PCF8574AT backpacks use $3F
    <lcd1602-pcf8574> class-size buffer: lcd
  end-module> import

  \ Set up I2C and the display, and turn the backlight on (~1.1 s)
  : init-lcd ( -- )
    sda-pin scl-pin 16 2 false addr i2c-bus
    <lcd1602-pcf8574> lcd init-object
    true lcd backlight!
  ;

  \ Clear the display and return the cursor home
  : lcd-clear ( -- ) lcd clear ;

  \ Move cursor to row (0-1) and col (0-15)
  : goto ( row col -- ) lcd set-cursor ;

  \ Print a string at the given row and column
  : lcd-print ( row col c-addr u -- ) lcd put-text ;

  \ Blank out a whole row (0-1)
  : lcd-clear-row ( row -- ) 0 s"                 " lcd-print ;

end-module> import
