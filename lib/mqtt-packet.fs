\ Build MQTT 3.1.1 packets in a buffer, ready to send over TCP
\ Included by mqtt.fs, inside its module.  No network code here

\ Every packet is: type byte, length of the rest, the rest.  Lengths up to 127
\ fit in one byte; longer ones need MQTT's multi-byte encoding, not done here
127 constant max-body
max-body 2 + constant max-packet

max-packet buffer: packet
variable packet-len

: x-packet-too-long ( -- ) ." MQTT packet too long" cr ;

\ Append one byte
: byte, ( b -- )
  packet-len @ max-packet < averts x-packet-too-long
  packet packet-len @ + c!  1 packet-len +!
;

: bytes, ( c-addr u -- ) 0 ?do dup i + c@ byte, loop drop ;

\ MQTT strings carry their length in front, as two bytes, high byte first
: string, ( c-addr u -- ) dup 8 rshift byte,  dup $FF and byte,  bytes, ;

\ The length isn't known yet, so leave a gap and fill it in at the end
: start-packet ( type -- ) 0 packet-len !  byte,  0 byte, ;
: end-packet ( -- c-addr u )
  packet-len @ 2 -  packet 1+ c!
  packet packet-len @
;

\ An empty user name means no login
: connect-packet ( D: client-id D: user-name D: password -- c-addr u )
  { D: client-id D: user-name D: password }
  user-name nip 0<> { login? }
  $10 start-packet
  s" MQTT" string,
  4 byte,                    \ protocol level 4 = MQTT 3.1.1
  login? if $C2 else $02 then byte,   \ user + password flags, clean session
  0 byte, 60 byte,           \ keep-alive: 60 s
  client-id string,
  login? if user-name string,  password string, then
  end-packet
;

\ QoS 0: no acknowledgement.  With retain the broker keeps the last value and
\ gives it to anyone who subscribes later
: publish-packet ( D: topic D: payload retain? -- c-addr u )
  { D: topic D: payload retain? }
  retain? if $31 else $30 then start-packet
  topic string,
  payload bytes,
  end-packet
;

\ Ask for the messages on a topic (packet number 1, QoS 0)
: subscribe-packet ( D: topic -- c-addr u )
  $82 start-packet  0 byte, 1 byte,  string,  0 byte,  end-packet
;

\ Find the first message in the bytes received: skip other packets, such as the
\ broker's answer to subscribe-packet.  Returns 0 0 if there isn't one
: find-message ( c-addr u -- c-addr' u' )
  0 0 { addr size len topic-len }
  begin size 2 >= while
    addr 1+ c@ 2 + to len
    len size > if 0 0 exit then
    addr c@ $F0 and $30 = if
      addr 2 + c@ 8 lshift  addr 3 + c@ or  to topic-len
      addr 4 + topic-len +  len 4 - topic-len - 0 max  exit
    then
    addr len + to addr  size len - to size
  repeat
  0 0
;

: disconnect-packet ( -- c-addr u ) $E0 start-packet end-packet ;
