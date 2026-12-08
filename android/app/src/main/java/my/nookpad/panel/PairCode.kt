package my.nookpad.panel

/**
 * Pairing with a typed code (Enter code), for when the pairing QR code cannot be scanned. The computer's pairing window
 * shows a six-digit code and its addresses; the user types both here. The code carries no certificate fingerprint, so
 * the phone first connects and reads the certificate the computer shows ([AgentLink.peek]), the user compares its
 * check code with the one on the computer, and only then is the code sent, over a connection pinned to that same
 * certificate ([AgentLink.claimCode]).
 */
object PairCode {
    /** The agent's Wi-Fi port unless the settings change it (lan.port). */
    const val DEFAULT_PORT = 8766

    /** Where to connect: the typed host and port. */
    data class Address(val host: String, val port: Int) {
        override fun toString(): String = if (port == DEFAULT_PORT) host else "$host:$port"
    }

    /**
     * The computer's address as typed: an IPv4 address or a host name, with an optional ":port" (default [DEFAULT_PORT]).
     * A pasted "https://" in front and a "/" behind are dropped. Null for anything else.
     */
    fun parseAddress(text: String): Address? {
        var s = text.trim().removePrefix("https://").removePrefix("http://").trimEnd('/')
        var port = DEFAULT_PORT
        val colon = s.lastIndexOf(':')
        if (colon >= 0) {
            port = s.substring(colon + 1).takeIf { it.length in 1..5 && it.all { c -> c in '0'..'9' } }?.toInt()
                ?.takeIf { it in 1..65535 } ?: return null
            s = s.substring(0, colon)
        }
        return if (AgentLink.PairLink.isHostName(s)) Address(s.trimEnd('.').lowercase(), port) else null
    }

    /** The six digits of a typed code ("482913", "482 913", "482-913"), or null. Only ASCII digits, as the agent wants. */
    fun parseCode(text: String): String? {
        val digits = text.filter { it != ' ' && it != '-' }
        return digits.takeIf { it.length == 6 && it.all { c -> c in '0'..'9' } }
    }

    /** The check code of a certificate fingerprint: its first 8 hex digits as "AB12 CD34", as the computer shows it. */
    fun check(fingerprint: String): String = fingerprint.take(8).uppercase().chunked(4).joinToString(" ")

    /** Why a refused claim was refused, from the agent's 403 answer ({"error":"wrong"|"expired"|"too-many-tries"}). */
    enum class Refusal { WRONG, EXPIRED, TOO_MANY_TRIES }

    fun refusal(body: String?): Refusal = when (runCatching { org.json.JSONObject(body ?: "").optString("error") }.getOrNull()) {
        "expired" -> Refusal.EXPIRED
        "too-many-tries" -> Refusal.TOO_MANY_TRIES
        else -> Refusal.WRONG // an agent from before Enter code answers a bare 403
    }
}
