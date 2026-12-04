# Local chats and profiles

Nota uses a local name/photo identity and direct or group conversations without
a server. Discovery is opt-in. Sidebar aliases and chat pins are local preferences;
message pins are synchronized. Pinned/Chat/Groups sections collapse independently.
People can remain visible after discovery or appear only while online. Groups
remain visible regardless of presence.

## Discovery and transport

Discovery uses multicast 239.255.78.79:47832, TTL 1, on private IPv4 subnets.
Announcements run every 60 seconds and a health probe every 10 seconds. Presence
expires after 150 seconds without a signal. Resume and network-address changes
restart discovery and transport. Nota does not change firewall rules.

TCP prefers port 47833. If it is already occupied, the listener selects an available
port and advertises it in discovery. Other bind errors remain errors and are retried
by the health monitor. Both outgoing and incoming connections have deadlines;
stopping the service closes active sockets and releases queued work.

Transport uses SslStream TLS 1.2 with mutual certificates. Windows DPAPI protects
the private key. Identity fingerprints are remembered on first contact; changes
are never accepted silently. Users can compare fingerprints out of band. First
contact itself is trust on first use, not automatic out-of-band verification.
[Microsoft SslStream documentation](https://learn.microsoft.com/en-us/dotnet/api/system.net.security.sslstream.authenticateasclient).

## Delivery and compatibility

Each recipient has a persistent outgoing queue. Stable message IDs make retries
idempotent. Positive receipts follow archive persistence. Protocol 1 receipts
identify the event, chat and message; mismatches leave the item queued. Unknown
future protocol versions are rejected without dropping the pending message.
Legacy protocol 0 remains compatible with its authenticated peer identity.
App release numbers do not have to match while the wire protocol is supported.

Text, quotes and images travel in one encrypted request, limited to 100,000 text
characters and 16 MB of images. Groups have fixed membership and send directly
to each member without relays. Sent/seen states require all recipients. Read
receipts apply only to messages actually visible in the active window.

Profile changes propagate while preserving local aliases. Incoming messages cannot
be edited. Editing/deleting previously shared outgoing messages stays local in this
version. Pin/unpin is shared. Typing events are transient, contain no draft text,
expire after six seconds and are not written to the outgoing queue.

## Storage and retention

profilo.json and rete.json hold public identity and delivery metadata. Messages
and drafts use GZip plus current-user DPAPI in .nota files. .nimg images are
encrypted without recompression. identita.bin protects the private certificate.
Migration verifies content before removing cleartext copies from the active archive.
Image caches are cleared at exit or the next startup after a crash.

Protection depends on Windows keys, not file extensions. Any software with access
to the same user's keys can decrypt the data. A portable password/recovery-key
export is not implemented. Copying the archive to another PC does not transfer
the ability to read it. Storage writes, queued events and receipts use transactional
recovery. Back up the entire folder with Nota closed.

Conversations expire seven days after creation. Completed personal notes expire
14 days after completion; pre-existing completed notes start from their migration
date. Presets are 1/3/7/14/30/60/90 days, with fixed deletion rules. Keep in chat
protects the local copy. Pins protect all copies; delayed pin events may restore
expired content after checking the original sender and recorded content hash.
Unpinning does not reset age. Cleanup removes orphan attachments and outdated
internal backups; current recovery copies reflect the retained content. External
backups are not modified.

Full uninstall has a separate confirmation and removes only Nota files in the
configured installation and data locations, not arbitrary Documents/AppData trees.
External backups are never followed or deleted.

## Verification boundary

Tests run two/three isolated loopback nodes with real TLS: offline queue/restart,
duplicates, image and quote payloads, groups, receipts, aliases, pins, protocol
compatibility and occupied TCP ports. WPF is rendered offscreen. Tests do not send
to real devices or external apps. Physical two-PC LAN, firewall and sleep/resume
behavior still need validation in the deployment network.
