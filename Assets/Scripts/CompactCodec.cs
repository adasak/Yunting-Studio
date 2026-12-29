using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;

/// <summary>
/// The compact build is an alternative encoding of Residence's original vertex
/// and light buffers. It is decoded by the same background reader. 'G' starts
/// with reserved DEFLATE block type 3, so it cannot match an old valid stream.
/// </summary>
public static class CompactCodec
{
    static bool Compact(byte[] bytes, byte which)
    {
        if(bytes.Length<4 || bytes[0]!='G')return false;
        if(bytes[1]!='C' || bytes[2]!=which || bytes[3]!='1')
            throw new InvalidDataException("无法识别精简资源版本");
        return true;
    }

    static byte[] Inflate(byte[] src,int offset,int length)
    {
        if(src.Length<=offset)throw new EndOfStreamException("精简资源缺少数据");
        var dest=new byte[length];
        using(var raw=new MemoryStream(src,offset,src.Length-offset,false))
        using(var stream=new DeflateStream(raw,CompressionMode.Decompress)){
            int total=0;
            while(total<length){
                int read=stream.Read(dest,total,length-total);
                if(read<=0)throw new EndOfStreamException("精简资源截断");
                total+=read;
            }
            if(stream.ReadByte()!=-1)throw new InvalidDataException("精简资源长度不一致");
        }
        return dest;
    }

    // Reverse a split 16-bit zigzag delta stream with a wrapping accumulator.
    static int Next(byte[] src,int start,int count,int j,int last)
    {
        int bits=src[start+j] | src[start+count+j]<<8;
        return (last+((bits>>1)^-(bits&1))) & 65535;
    }

    [StructLayout(LayoutKind.Explicit)]
    struct FloatBits
    {
        [FieldOffset(0)]public float value;
        [FieldOffset(0)]public uint raw;
    }

    public static byte[] Mesh(byte[] bytes,int vertices,int indices)
    {
        int outputSize=checked(vertices*28+indices*2);
        if(!Compact(bytes,(byte)'M'))return Inflate(bytes,0,outputSize);
        if(bytes.Length<=28 || !BitConverter.IsLittleEndian)
            throw new InvalidDataException("精简网格格式不正确");
        byte[] src=Inflate(bytes,28,checked(vertices*22+indices*2));
        byte[] dst=new byte[outputSize];
        var bits=new FloatBits();
        for(int axis=0;axis<3;axis++){
            float origin=BitConverter.ToSingle(bytes,4+axis*4);
            float step=BitConverter.ToSingle(bytes,16+axis*4);
            if(!(Math.Abs(origin)<10000 && step>0 && step<1))
                throw new InvalidDataException("网格范围异常");
            int x=0,offset=axis*vertices*2;
            for(int j=0,d=axis*4;j<vertices;j++,d+=28){
                x=Next(src,offset,vertices,j,x);
                bits.value=origin+step*x;
                uint v=bits.raw;
                dst[d]=(byte)v;dst[d+1]=(byte)(v>>8);dst[d+2]=(byte)(v>>16);dst[d+3]=(byte)(v>>24);
            }
        }
        // Normals use byte deltas, all material, UV and GI codes are absolute.
        for(int c=0;c<16;c++){
            int value=0,s=(6+c)*vertices;
            if(c<3){
                for(int j=0,d=12+c;j<vertices;j++,d+=28){
                    value=(value+src[s+j])&255;
                    dst[d]=(byte)value;
                }
            }else{
                for(int j=0,d=12+c;j<vertices;j++,d+=28)dst[d]=src[s+j];
            }
        }
        for(int j=0,k=0,d=vertices*28;j<indices;j++,d+=2){
            k=Next(src,vertices*22,indices,j,k);
            if(k>=vertices)throw new InvalidDataException("网格索引越界");
            dst[d]=(byte)k;dst[d+1]=(byte)(k>>8);
        }
        return dst;
    }

    public static byte[] Light(byte[] bytes,int width,int height)
    {
        int area=checked(width*height);
        if(!Compact(bytes,(byte)'L'))return Inflate(bytes,0,area*4);
        byte[] src=Inflate(bytes,8,area*4);
        byte[] dst=new byte[area*4];
        for(int ch=0;ch<4;ch++){
            int step=bytes[4+ch],s=ch*area,target=ch;
            if(step<1||step>16)throw new InvalidDataException("光照量化步长异常");
            for(int y=0;y<height;y++){
                int px=0;
                for(int x=0;x<width;x++,target+=4){
                    px=(px+src[s++])&255;
                    dst[target]=(byte)Math.Min(255,px*step);
                }
            }
        }
        return dst;
    }
}
