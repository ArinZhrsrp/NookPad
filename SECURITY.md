# Security policy

Please report vulnerabilities through [GitHub private vulnerability reporting](https://github.com/ArinZhrsrp/NookPad/security/advisories/new).
Include the affected version, operating system, connection mode (USB, paired Wi-Fi or the Safari web app), reproduction steps and impact.
Do not include access tokens, pairing keys, calendar URLs or personal session transcripts.

Security fixes target the latest release. Install the latest agent and Android app together when a fix changes both sides.

Nookpad can run shortcuts and control local applications. Keep the agent on loopback, its key-checked USB tunnel, its
authenticated, pinned-TLS Wi-Fi connection (port 8766) or, for an iPhone or iPad in Safari, its web app port (8768,
open only with Wi-Fi), whose TLS certificate comes from a certificate authority the agent makes for this computer and
whose browsers each hold a key paired with a one-time code. Custom HTML widgets are sandboxed; they must use the documented widget messaging interface.

Do not put a proxy in front of the local port (`127.0.0.1:8765`) to reach it from another device. It has no password
because only programs on this computer can reach it. A proxy that serves it on the network gives every device there the
settings page, so anyone on that network can add a command widget that runs any command; a proxy that also marks itself
as the phone (`X-Nookpad-App`) lets them answer Claude Code permission prompts. It weakens the checks that keep web
pages away, too: a rewritten `Host` lets DNS rebinding through, and the `Sec-Fetch-Site` check no longer helps for
browsers that do not send it or for a proxy that drops it, as a hand-written WebSocket relay often does. To use
Nookpad from another device, pair it over Wi-Fi or Tailscale instead.
