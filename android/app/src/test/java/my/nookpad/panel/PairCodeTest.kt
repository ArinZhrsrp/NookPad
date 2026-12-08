package my.nookpad.panel

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

/** Enter code: the address and the six-digit code as typed, the check code, and the agent's reasons for a refusal. */
class PairCodeTest {
    @Test
    fun anAddressWithoutAPortUsesTheWifiPort() {
        assertEquals(PairCode.Address("192.168.1.20", 8766), PairCode.parseAddress(" 192.168.1.20 "))
        assertEquals(PairCode.Address("desk-pc.local", 8766), PairCode.parseAddress("Desk-PC.local"))
        assertEquals("192.168.1.20", PairCode.parseAddress("192.168.1.20").toString())
    }

    @Test
    fun aPortMayBeTyped() {
        assertEquals(PairCode.Address("192.168.1.20", 8770), PairCode.parseAddress("192.168.1.20:8770"))
        assertEquals("desk:8770", PairCode.parseAddress("desk:8770").toString())
    }

    @Test
    fun aPastedLinkPrefixIsDropped() {
        assertEquals(PairCode.Address("192.168.1.20", 8766), PairCode.parseAddress("https://192.168.1.20:8766/"))
    }

    @Test
    fun anythingElseIsNotAnAddress() {
        listOf("", " ", "192.168.1.20:", "192.168.1.20:0", "192.168.1.20:65536", "192.168.1.20:87a6", "bad_host",
            "192.168.1.20, 10.0.0.5", "-desk", "desk..lan", "::1", "[fe80::1]:8766").forEach {
            assertNull(it, PairCode.parseAddress(it))
        }
    }

    @Test
    fun theCodeIsSixAsciiDigitsMaybeGrouped() {
        assertEquals("482913", PairCode.parseCode("482913"))
        assertEquals("482913", PairCode.parseCode(" 482 913 "))
        assertEquals("012345", PairCode.parseCode("012-345"))
        listOf("", "48291", "4829134", "48291a", "４８２９１３", "١٢٣٤٥٦").forEach { assertNull(it, PairCode.parseCode(it)) }
    }

    @Test
    fun theCheckCodeMatchesTheComputers() {
        // the agent's PairingCodes.Check: the first 8 hex digits of the SHA-256 fingerprint, upper case, in two groups
        assertEquals("AB12 CD34", PairCode.check("ab12cd34" + "0".repeat(56)))
    }

    @Test
    fun aRefusalSaysWhy() {
        assertEquals(PairCode.Refusal.WRONG, PairCode.refusal("""{"error":"wrong"}"""))
        assertEquals(PairCode.Refusal.EXPIRED, PairCode.refusal("""{"error":"expired"}"""))
        assertEquals(PairCode.Refusal.TOO_MANY_TRIES, PairCode.refusal("""{"error":"too-many-tries"}"""))
        // an older agent answers a bare 403
        assertEquals(PairCode.Refusal.WRONG, PairCode.refusal(""))
        assertEquals(PairCode.Refusal.WRONG, PairCode.refusal(null))
        assertEquals(PairCode.Refusal.WRONG, PairCode.refusal("<html>"))
    }
}
