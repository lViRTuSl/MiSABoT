"""Misa Online UDP paket çözücü (pasif; yalnız MisaKayit'in oyun.pcap dosyasını okur).
Yapı (18 Ara 2026 kayıtlarıyla doğrulandı):
  6 bit işleyici (el sıkışma 0, oturum 2 bit, istemci 3 bit)
  32 bit başlık: geçmiş sayısı 4 | ack 14 | seq 14, sonra (sayı+1)*32 bit ack geçmişi
  16 bit X (alt 10 bit = ack mod 1024) + 1 bit paket bilgisi + 10 bit saat (ms mod 1000) + 1 bit sunucu kare zamanı
  standart UE5 bunch'ları; sonda iki sonlandırıcı bit
Oyun verisinin tamamı kanal 2'de güvenilmez bunch olarak gider: Iris replikasyonu (DataStream). Sırada Iris çözümü var.
Kullanım: python3 ue_paket.py oyun.pcap
"""
import struct,sys,collections
def oku(p):
    f=open(p,'rb').read(); o=24; P=[]
    while o+16<=len(f):
        s,u,c,l=struct.unpack('<IIII',f[o:o+16]); b=f[o+16:o+16+c]; o+=16+c
        ihl=(b[0]&15)*4
        if b[9]!=17: continue
        sp=b[ihl]<<8|b[ihl+1]
        P.append((s+u/1e6, sp!=10803, b[ihl+8:]))
    return P
class BR:
    def __init__(s,d):
        s.d=d; last=d[-1]; s.n=len(d)*8-1-(8-last.bit_length()) if last else len(d)*8; s.p=0
    def b(s):
        if s.p>=s.n: raise EOFError
        v=(s.d[s.p>>3]>>(s.p&7))&1; s.p+=1; return v
    def bits(s,k):
        v=0
        for i in range(k): v|=s.b()<<i
        return v
    def ser(s,mx):  # SerializeInt
        v=0;m=1
        while v+m<mx and m:
            if s.b(): v|=m
            m<<=1
        return v
    def packed(s):
        v=0;sh=0
        while True:
            x=s.bits(8); v|=(x>>1)<<sh; sh+=7
            if not x&1: return v
    def left(s): return s.n-s.p
def bun2(r):
    B={'open':0,'close':0}
    B['ctl']=r.b()
    if B['ctl']:
        B['open']=r.b(); B['close']=r.b()
        if B['close']: B['reason']=r.ser(15)
    B['paused']=r.b(); B['rel']=r.b(); B['ch']=r.packed()
    B['exp']=r.b(); B['mbm']=r.b(); B['part']=r.b()
    if B['rel']: B['chseq']=r.bits(10)
    B['pi']=B['pf']=0
    if B['part']: B['pi']=r.b(); B['pf']=r.b()
    B['name']=None
    if B['rel'] or B['open']:
        if r.b(): B['name']=r.packed()
        else:
            n=r.bits(32); B['name']=bytes(r.bits(8) for _ in range(n)); r.bits(32)
    B['nb']=r.ser(8192); B['pos']=r.p; r.p+=B['nb']
    return B
def paket2(y):
    r=BR(y); r.p=6; h=r.bits(32); r.p+=32*((h&15)+1)+28; r.n-=1
    L=[]
    while r.left()>0: L.append(bun2(r))
    return h>>18, r, L
def fstr(r):
    n=r.bits(32)
    if n>=0x80000000: n-=1<<32
    if n<0: s=bytes(r.bits(8) for _ in range(-n*2)).decode('utf-16le','replace')
    else: s=bytes(r.bits(8) for _ in range(n)).decode('latin1')
    return s.rstrip('\0')
def guid(r): return r.packed()
def loadobj(r,out,depth=0):
    g=guid(r)
    if g==0 or depth>16: return g
    fl=r.bits(8)
    if fl&1:
        o=loadobj(r,out,depth+1); p=fstr(r)
        if fl&4: r.bits(32)
        out.append((g,o,p))
    return g
def exports(r):
    out=[]
    r.b()  # bHasRepLayoutExport
    n=r.bits(32)
    if n>500: raise ValueError('n')
    for _ in range(n): loadobj(r,out)
    return out

if __name__=='__main__':
    P=oku(sys.argv[1]); C=collections.Counter(); hata=0
    for t,g,y in P:
        try: s,r,L=paket2(y)
        except Exception: hata+=1; continue
        for B in L: C[('giden' if g else 'gelen', B['ch'])]+=1
    print('paket',len(P),'çözülemeyen',hata); print(C.most_common(6))
