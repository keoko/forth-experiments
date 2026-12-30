\ Small 3-5 V water pump switched by a relay module
\ Wiring: see pico2w-pump/README.md

pin import

16 constant relay-pin        \ GP16, physical pin 21 — relay module IN
10000 constant max-pump-ms   \ pump-for refuses longer runs: a safety limit

\ false: the relay switches on when IN is HIGH ("high level trigger"), like
\ the module tested here.
\ true: it switches on when IN is pulled LOW ("low level trigger"). Those pull
\ IN up to their own 5 V, and driving it high with 3.3 V can leave the relay
\ on, so we switch off by letting the pin float instead.
\ Not sure which you have? See "Which trigger type" in the README.
false constant active-low?

variable pump-state          \ true while the pump is switched on

\ No time limit: for testing the relay. To water a plant, use pump-for.
: pump-on ( -- )
  true pump-state !
  active-low? if
    low relay-pin pin!  relay-pin output-pin
  else
    high relay-pin pin!  relay-pin output-pin
  then
;

: pump-off ( -- )
  active-low? if
    relay-pin input-pin  relay-pin floating-pin   \ the module's pull-up turns it off
  else
    low relay-pin pin!  relay-pin output-pin
  then
  false pump-state !
;

\ What we last asked for, not proof that the relay really switched
: pump? ( -- flag ) pump-state @ ;

\ Run the pump for ms milliseconds, then stop. Blocks the REPL meanwhile:
\ press Ctrl-C to reboot the Pico, which stops the pump early.
: pump-for ( ms -- )
  dup 0<  over max-pump-ms >  or if
    drop ." refused: 0 to " max-pump-ms . ." ms only" cr exit
  then
  pump-on  ms  pump-off
;

pump-off                     \ make sure the pump is off as soon as this loads
