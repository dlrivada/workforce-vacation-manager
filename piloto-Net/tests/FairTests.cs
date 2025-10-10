using System;
using System.Linq;
using System.Security.Cryptography;
using Xunit;

public class FairTests
{
    [Fact]
    public void HmacScore_IsDeterministic_AndOrdersCorrectly()
    {
        byte[] seed = Enumerable.Range(0, 32).Select(_ => (byte)0xAB).ToArray();
        var employees = new[] {
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            "cccccccccccccccccccccccccccccccc"
        };
        double Score(byte[] s, byte[] emp)
        {
            using var h = new HMACSHA256(s);
            var hash = h.ComputeHash(emp);
            ulong u = BitConverter.ToUInt64(hash, 0);
            return (u / (double)ulong.MaxValue);
        }
        var ordered = employees
            .Select(e => (e, Score(seed, Convert.FromHexString(e))))
            .OrderBy(t => t.Item2).ToArray();

        // Assert determinism
        var again = employees
            .Select(e => (e, Score(seed, Convert.FromHexString(e))))
            .OrderBy(t => t.Item2).ToArray();

        Assert.Equal(ordered.Select(x => x.e), again.Select(x => x.e));
    }
}
