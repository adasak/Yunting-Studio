using System;
using System.IO;

// Exercise the very same decoder used by the Unity client, without starting the engine.
internal static class CodecTests
{
    internal static void Read(string path)
    {
        using (var r = new BinaryReader(File.OpenRead(path)))
        {
            if (r.ReadInt32() != 0x57593131) throw new InvalidDataException("Container magic");
            int header = r.ReadInt32();
            if (header < 2 || header > 1024 * 1024) throw new InvalidDataException("JSON length");
            r.BaseStream.Seek(header, SeekOrigin.Current);
            int count = 0, triangles = 0;
            for (int n; (n = r.ReadByte()) != 0; )
            {
                byte glass = r.ReadByte();
                int nv = r.ReadInt32(), ni = r.ReadInt32(), size = r.ReadInt32();
                if (glass > 1 || nv < 1 || nv > 65535 || ni < 3 || ni > 60000 || ni % 3 != 0 ||
                    size < 29 || size > 2500000 || ++count > 1600) throw new InvalidDataException("Batch bounds");
                r.ReadBytes(n);
                byte[] src = r.ReadBytes(size);
                if (src.Length != size || src[0] != 'G') throw new InvalidDataException("Compact payload");
                byte[] data = CompactCodec.Mesh(src, nv, ni);
                if (data.Length != nv * 28 + ni * 2) throw new InvalidDataException("Buffer size");
                // Verify XYZ bounds after decoding.
                for (int v = 0; v < nv * 28; v += 28)
                {
                    for (int axis = 0; axis < 3; axis++)
                        if (!(Math.Abs(BitConverter.ToSingle(data, v + axis * 4)) < 10000))
                            throw new InvalidDataException("Non-finite or out-of-range position");
                }
                triangles += ni / 3;
            }
            if (count == 0 || r.BaseStream.Position != r.BaseStream.Length)
                throw new InvalidDataException("End marker");
            Console.WriteLine("GCM1: {0} batches, {1} triangles, valid indices", count, triangles);
        }
    }
}
