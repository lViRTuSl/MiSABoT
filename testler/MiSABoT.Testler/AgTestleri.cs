using System.Text;
using Xunit;

namespace MiSABoT.Testler;

public class AgTestleri
{
    [Fact]
    public void UeBaslikSeqAck()
    {
        // 6 bit işleyici=2, geçmiş=1, ack=1234, seq=4321
        ulong h = 1 | (1234UL << 4) | (4321UL << 18); ulong v = 2 | (h << 6);
        var b = new byte[8]; for (int i = 0; i < 8; i++) b[i] = (byte)(v >> (8 * i));
        Assert.True(AgDestek.UeBaslik(b, 0, 8, out int seq, out int ack));
        Assert.Equal(4321, seq); Assert.Equal(1234, ack);
    }

    [Fact]
    public void KaymaliAdlarBulunur()
    {
        var a = Encoding.ASCII.GetBytes("xxPL_Empire_1_3\0yyMsg_NoTarget\0");
        // 3 bit kaydır
        var b = new byte[a.Length + 1]; for (int i = 0; i < a.Length; i++) { b[i] |= (byte)(a[i] << 3); b[i + 1] |= (byte)(a[i] >> 5); }
        var l = AgDestek.Adlar(b, 0, b.Length);
        Assert.Contains("PL_Empire_1_3", l); Assert.Contains("Msg_NoTarget", l);
    }
}
