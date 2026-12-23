// Hallow VPN 1.8 - WireGuard's download list is now checked with its own signify signature (Ed25519), not just HTTPS.
//   * latest.sig is a signify "embedded" file: "untrusted comment: ...", then base64("Ed" + 8-byte key number + 64-byte signature),
//     then the signed text itself (the "<blake2b-256>  <file name>" lines). The signature covers exactly that text.
//   * WireGuard's release key is built in (WireGuard for Windows' own updater uses the same one); its key number must match the
//     signature's. Anything else - a missing, broken or wrong-key signature, or a text that was changed - and nothing is downloaded.
//   * .NET Framework has no Ed25519, so it's here: RFC 8032's verification (section 5.1.7) on System.Numerics.BigInteger, checked
//     against RFC 8032's test vectors and a real latest.sig saved once. Verification only - there's no signing and no secret key.
using System;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace HallowVPN
{
    public static class Ed25519
    {
        static readonly BigInteger P = BigInteger.Pow(2, 255) - 19;
        static readonly BigInteger L = BigInteger.Pow(2, 252) + BigInteger.Parse("27742317777372353535851937790883648493");
        static readonly BigInteger D = Mod(-121665 * Inv(121666));
        static readonly BigInteger SqrtM1 = BigInteger.ModPow(2, (P - 1) / 4, P);
        static readonly BigInteger[] B = BasePoint();

        static BigInteger Mod(BigInteger a) { var r = a % P; return r.Sign < 0 ? r + P : r; }
        static BigInteger Inv(BigInteger a) { return BigInteger.ModPow(Mod(a), P - 2, P); }
        static BigInteger[] BasePoint()
        {
            var y = Mod(4 * Inv(5)); var x = RecoverX(y, 0);
            return new[] { x, y, BigInteger.One, Mod(x * y) };
        }
        // extended coordinates (X, Y, Z, T), x = X/Z, y = Y/Z, x*y = T/Z
        static BigInteger[] Add(BigInteger[] p, BigInteger[] q)
        {
            var a = Mod((p[1] - p[0]) * (q[1] - q[0])); var b = Mod((p[1] + p[0]) * (q[1] + q[0]));
            var c = Mod(2 * p[3] * q[3] * D); var d = Mod(2 * p[2] * q[2]);
            var e = b - a; var f = d - c; var g = d + c; var h = b + a;
            return new[] { Mod(e * f), Mod(g * h), Mod(f * g), Mod(e * h) };
        }
        static BigInteger[] Mul(BigInteger s, BigInteger[] p)
        {
            var q = new[] { BigInteger.Zero, BigInteger.One, BigInteger.One, BigInteger.Zero };
            while (s.Sign > 0) { if (!s.IsEven) q = Add(q, p); p = Add(p, p); s >>= 1; }
            return q;
        }
        static bool Equal(BigInteger[] p, BigInteger[] q)
        {
            return Mod(p[0] * q[2] - q[0] * p[2]).IsZero && Mod(p[1] * q[2] - q[1] * p[2]).IsZero;
        }
        // null = no such point
        static BigInteger? RecoverXOrNull(BigInteger y, int sign)
        {
            if (y >= P) return null;
            var x2 = Mod((y * y - 1) * Inv(D * y * y + 1));
            if (x2.IsZero) { if (sign != 0) return null; return BigInteger.Zero; }
            var x = BigInteger.ModPow(x2, (P + 3) / 8, P);
            if (!Mod(x * x - x2).IsZero) x = Mod(x * SqrtM1);
            if (!Mod(x * x - x2).IsZero) return null;
            if ((int)(x & 1) != sign) x = P - x;
            return x;
        }
        static BigInteger RecoverX(BigInteger y, int sign) { var x = RecoverXOrNull(y, sign); if (x == null) throw new ArgumentException("not a point"); return x.Value; }
        // little-endian, unsigned
        static BigInteger Num(byte[] b, int off, int len)
        {
            var t = new byte[len + 1]; Array.Copy(b, off, t, 0, len); return new BigInteger(t);
        }
        static BigInteger[] Decompress(byte[] b, int off)
        {
            if (b.Length < off + 32) return null;
            var c = new byte[32]; Array.Copy(b, off, c, 0, 32);
            int sign = c[31] >> 7; c[31] &= 0x7F;
            var y = Num(c, 0, 32); var x = RecoverXOrNull(y, sign);
            if (x == null) return null;
            return new[] { x.Value, y, BigInteger.One, Mod(x.Value * y) };
        }
        // RFC 8032 5.1.7: [S]B = R + [SHA-512(R || A || M) mod L]A
        public static bool Verify(byte[] publicKey, byte[] message, byte[] signature)
        {
            try
            {
                if (publicKey == null || publicKey.Length != 32 || signature == null || signature.Length != 64 || message == null) return false;
                var a = Decompress(publicKey, 0); if (a == null) return false;
                var r = Decompress(signature, 0); if (r == null) return false;
                var s = Num(signature, 32, 32); if (s >= L) return false;
                byte[] h;
                using (var sha = SHA512.Create())
                {
                    var all = new byte[64 + message.Length];
                    Array.Copy(signature, 0, all, 0, 32); Array.Copy(publicKey, 0, all, 32, 32); Array.Copy(message, 0, all, 64, message.Length);
                    h = sha.ComputeHash(all);
                }
                var k = Num(h, 0, 64) % L;
                return Equal(Mul(s, B), Add(r, Mul(k, a)));
            }
            catch { return false; }
        }
    }

    public static class Signify
    {
        // WireGuard for Windows' release key (wireguard-windows-release.pub; the same key is in wireguard.exe's own updater)
        public const string WireGuardKey = "RWRNqGKtBXftKTKPpBPGDMe8jHLnFQ0EdRy8Wg0apV6vTDFLAODD83G4";

        public class Embedded { public byte[] KeyNum, Sig, Message; }
        // "untrusted comment: ...\n<base64>\n<message>" - null when it isn't one. Windows line ends are read as \n.
        public static Embedded Parse(string file)
        {
            if (file == null) return null;
            var t = file.Replace("\r\n", "\n");
            if (!t.StartsWith("untrusted comment: ")) return null;
            int a = t.IndexOf('\n'); if (a < 0) return null;
            int b = t.IndexOf('\n', a + 1); if (b < 0) return null;
            byte[] raw; try { raw = Convert.FromBase64String(t.Substring(a + 1, b - a - 1).Trim()); } catch { return null; }
            if (raw.Length != 74 || raw[0] != (byte)'E' || raw[1] != (byte)'d') return null;
            return new Embedded { KeyNum = raw.Skip(2).Take(8).ToArray(), Sig = raw.Skip(10).ToArray(), Message = Encoding.UTF8.GetBytes(t.Substring(b + 1)) };
        }
        // a signify public key: base64("Ed" + 8-byte key number + 32-byte key); null = not one
        public static byte[] Key(string base64, out byte[] keyNum)
        {
            keyNum = null; byte[] raw;
            try { raw = Convert.FromBase64String((base64 ?? "").Trim()); } catch { return null; }
            if (raw.Length != 42 || raw[0] != (byte)'E' || raw[1] != (byte)'d') return null;
            keyNum = raw.Skip(2).Take(8).ToArray(); return raw.Skip(10).ToArray();
        }
        // null = signed by that key; else why not (said in the app)
        public static string Check(string file, string publicKey)
        {
            var e = Parse(file);
            if (e == null) return "WireGuard's download list has no valid signature - not downloading anything.";
            byte[] num; var key = Key(publicKey, out num);
            if (key == null) return "WireGuard's release key is missing - not downloading anything.";
            if (!e.KeyNum.SequenceEqual(num)) return "WireGuard's download list is signed with a key that isn't WireGuard's release key - not downloading anything.";
            if (!Ed25519.Verify(key, e.Message, e.Sig)) return "WireGuard's download list doesn't match its signature (it was changed on the way) - not downloading anything.";
            return null;
        }
        // the signed part only - so the hashes used are always ones the signature covers
        public static string SignedText(string file) { var e = Parse(file); return e == null ? null : Encoding.UTF8.GetString(e.Message); }
    }
}
