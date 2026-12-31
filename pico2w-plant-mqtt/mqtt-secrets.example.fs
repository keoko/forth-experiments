\ Copy to mqtt-secrets.fs (ignored by git) and fill in your broker
: broker-ip ( -- ip ) 192 168 1 10 net-misc::make-ipv4-addr ;
1883 constant broker-port
: broker-user ( -- c-addr u ) s" plant" ;
: broker-pass ( -- c-addr u ) s" my-password" ;
