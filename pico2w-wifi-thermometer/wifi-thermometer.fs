\ Needs the CYW43 driver and zeptoIP in flash: run `make cyw43-fw` and `make net` once
\ Needs wifi-secrets.fs next to this file: copy wifi-secrets.example.fs and edit it

#include ../pico2w-thermometer/thermometer.fs
#include ../lib/wifi.fs
#include wifi-secrets.fs

: wifi-hostname ( -- c-addr u ) s" pico.local" ;
80 constant http-port

\ 246 -> prints "24.6"
: .tenths ( n -- ) dup abs 0 <# #tenths rot sign #> type ;

\ The page at http://pico.local/ ; ." output goes to the browser here
: serve-temp ( -- )
  s" text/html" net-http::http-ok.
  ." <html><head><title>Pico thermometer</title>" cr
  .\" <meta http-equiv=\"refresh\" content=\"5\"></head>" cr
  ." <body><h1>" tenths @ .tenths ." &deg;C</h1>" cr
  ." <p>ADC reading: " raw @ . ." </p></body></html>" cr
;

: start-wifi-thermometer ( -- )
  start-thermometer
  cr ." Joining WiFi..."
  wifi-ssid wifi-pass wifi-hostname wifi-power-mode wifi-join::init-wifi-pm
  http-port pico-w-net::my-interface @ net-http::start-server
  ['] serve-temp s" /" net-http::register-fixed-uri
  cr ." Open http://pico.local/ or the IPv4 address above"
;
