\ Copy to wifi-secrets.fs (ignored by git) and fill in your network
: wifi-ssid ( -- c-addr u ) s" my-network" ;
: wifi-pass ( -- c-addr u ) s" my-password" ;

\ If the Pico joins but never gets an IPv4 address, uncomment these and use an
\ address the router doesn't give to anything else, and the router's own address
\ 192 168 1 250 net-misc::make-ipv4-addr to fixed-ip
\ 192 168 1 1 net-misc::make-ipv4-addr to fixed-gateway
