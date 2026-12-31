\ A small MQTT client for WiFi.  Include lib/wifi.fs first, and
\ join the network before calling mqtt::connect
\
\ broker-ip 1883 s" client-id" s" user" s" password" mqtt::connect if
\   s" some/topic" s" hello" true mqtt::publish
\   s" other/topic" mqtt::fetch type
\   mqtt::disconnect
\ then

begin-module mqtt
  oo import
  task import
  systick import
  net import
  net-ipv4 import
  net-consts import

#include mqtt-packet.fs

  50000 constant reply-timeout     \ 5 s, in ticks of 100 us

  \ How the last connect went: 0 = accepted, 1-5 = the broker's refusal code
  -1 constant no-connection        \ nobody answered at that address and port
  -2 constant no-reply             \ connected, but no answer to our login
  variable status
  no-connection status !

  variable endpoint                \ zeptoIP's end of the TCP connection, or 0
  0 endpoint !

  : interface ( -- interface ) pico-w-net::my-interface @ ;
  : tcp-state ( -- state ) endpoint @ endpoint-tcp-state@ ;
  : event-done ( -- ) endpoint @ interface endpoint-done ;

  : wait-with-timeout ( endpoint interface ticks -- )
    { ticks } ['] wait-ready-endpoint ticks with-timeout
  ;

  \ Wait for something to happen on the connection: a new state or new data.
  \ Call event-done after looking at it.  After a timeout, try leaves its
  \ exception number and three stale cells
  : next-event ( deadline -- timed-out? )
    systick-counter - { ticks }
    ticks 0<= if true exit then
    endpoint @ interface ticks ['] wait-with-timeout try
    dup ['] x-timed-out = if 2drop 2drop true else ?raise false then
  ;

  \ zeptoIP keeps retrying when the broker refuses the connection, so a broker
  \ that isn't running usually shows up as a timeout
  : wait-connected ( -- connected? )
    systick-counter reply-timeout + { deadline }
    begin
      tcp-state TCP_ESTABLISHED = if true exit then
      tcp-state TCP_CLOSED = if false exit then
      deadline next-event if false exit then
      event-done
    again
  ;

  \ The reply to a login is four bytes: $20, 2, flags, return code
  : wait-login ( -- status )
    systick-counter reply-timeout + { deadline }
    begin
      deadline next-event if no-reply exit then
      endpoint @ endpoint-rx-data@ { reply size }
      size 4 >= if
        reply c@ $20 = if reply 3 + c@ else no-reply then
        event-done exit
      then
      event-done
      tcp-state TCP_ESTABLISHED <> if no-reply exit then
    again
  ;

  : send ( c-addr u -- ) endpoint @ interface send-tcp-endpoint ;

  \ Close the TCP connection, if there is one
  : close ( -- )
    endpoint @ 0 endpoint !
    ?dup if interface close-tcp-endpoint then
  ;

  \ Connect to a broker and log in
  : connect ( ip port D: client-id D: user-name D: password -- ok? )
    { ip port D: client-id D: user-name D: password }
    close
    no-connection status !
    EPHEMERAL_PORT ip port interface allocate-tcp-connect-ipv4-endpoint
    not if drop false exit then
    endpoint !
    wait-connected if
      client-id user-name password connect-packet send
      wait-login status !
    then
    status @ 0= dup not if close then
  ;

  : publish ( D: topic D: payload retain? -- ) publish-packet send ;

  : connected? ( -- flag ) tcp-state TCP_ESTABLISHED = ;

  10000 constant fetch-time        \ 1 s, in ticks of 100 us
  64 constant inbox-size           \ longer messages are ignored
  inbox-size buffer: inbox
  variable inbox-len

  \ Append what just arrived, as far as it fits
  : receive ( -- )
    endpoint @ endpoint-rx-data@  inbox-size inbox-len @ - min { addr size }
    addr inbox inbox-len @ + size move  size inbox-len +!
  ;

  \ Get the message the broker has kept (retained) for a topic, or an empty
  \ string.  Collects everything for a second, as it can arrive in pieces.
  \ The result is only valid until the next fetch
  : fetch ( D: topic -- c-addr u )
    0 inbox-len !
    subscribe-packet send
    systick-counter fetch-time + { deadline }
    begin deadline next-event not while receive event-done repeat
    inbox inbox-len @ find-message
  ;

  : disconnect ( -- ) disconnect-packet send close ;

  : .status ( -- )
    status @ case
      0 of ." accepted" endof
      no-connection of ." no connection to the broker" endof
      no-reply of ." the broker didn't answer the login" endof
      4 of ." refused, check the user name and password" endof
      5 of ." refused, check the user name and password" endof
      ." refused, code " dup .
    endcase
  ;
end-module
