\ Soil moisture on a web page, for a phone or computer on the same network
\ Needs the CYW43 driver and zeptoIP in flash: run `make cyw43-fw` and `make net` once
\ Needs ../pico2w-wifi-thermometer/wifi-secrets.fs, see that project's README

#include ../pico2w-soil-moisture/soil-moisture.fs
#include ../lib/wifi.fs
#include ../pico2w-wifi-thermometer/wifi-secrets.fs

: wifi-hostname ( -- c-addr u ) s" pico.local" ;
80 constant http-port

\ Rough starting points: replace them with what you see in your own pot
30 constant dry-below        \ percent: "needs water" under this
70 constant wet-above        \ percent: "very wet" over this

\ Print a number without the trailing space that . adds
: .number ( u -- ) 0 <# #s #> type ;

: .status ( percent -- )
  dup dry-below < if drop ." Needs water" exit then
  wet-above > if ." Very wet" else ." Fine" then
;

\ The page at http://pico.local/ ; ." output goes to the browser here
: serve-plant ( -- )
  percent @ { now }          \ one reading for the whole page
  s" text/html" net-http::http-ok.
  ." <html><head><title>My plant</title>" cr
  .\" <meta name=\"viewport\" content=\"width=device-width\">" cr
  .\" <meta http-equiv=\"refresh\" content=\"5\"></head>" cr
  ." <body><h1>" now .status ." </h1>" cr
  ." <p>Soil moisture: " now .number ." %</p>" cr
  ." <progress max=100 value=" now .number ." ></progress>" cr
  ." <p>ADC reading: " raw @ .number ." </p></body></html>" cr
;

: start-plant-page ( -- )
  start-moisture
  cr ." Joining WiFi..."
  wifi-ssid wifi-pass wifi-hostname wifi-power-mode wifi-join::init-wifi-pm
  http-port pico-w-net::my-interface @ net-http::start-server
  ['] serve-plant s" /" net-http::register-fixed-uri
  cr ." Open http://pico.local/ or the IPv4 address above"
;
