using System;
using System.IO;
using System.Linq;

namespace Brio.MCDF.API.Data;

public class MareCharaFileHeader(byte Version, MareCharaFileData CharaFileData)
{
    public static readonly byte CurrentVersion = 1;

    public byte Version { get; set; } = Version;
    public MareCharaFileData CharaFileData { get; set; } = CharaFileData;
    public string FilePath { get; private set; } = string.Empty;

    public void WriteToStream(BinaryWriter writer)
    {
        writer.Write('M');
        writer.Write('C');
        writer.Write('D');
        writer.Write('F');
        writer.Write(Version);
        var charaFileDataArray = CharaFileData.ToByteArray();
        writer.Write(charaFileDataArray.Length);
        writer.Write(charaFileDataArray);
    }
    public static MareCharaFileHeader? FromBinaryReader(string path, BinaryReader reader)
    {
        var chars = new string(reader.ReadChars(4));
        if(!string.Equals(chars, "MCDF", StringComparison.Ordinal)) throw new InvalidDataException("Not a Mare Chara File");

        MareCharaFileHeader? decoded = null;

        var version = reader.ReadByte();
        if(version == 1)
        {
            // LZ4 的壓縮比上限是 255 倍，宣告的內容比這更大就是壞檔；先擋下來才不會照著配置記憶體。
            var maxContentLength = new FileInfo(path).Length * 255;

            var dataLength = reader.ReadInt32();
            if(dataLength < 0 || dataLength > maxContentLength)
                throw new InvalidDataException("MCDF header length is out of range");

            decoded = new(version, MareCharaFileData.FromByteArray(reader.ReadBytes(dataLength)))
            {
                FilePath = path,
            };

            ValidateFiles(decoded.CharaFileData, maxContentLength);
        }

        return decoded;
    }

    /// <summary>Hash 之後會組成暫存檔名、Length 會拿來配置緩衝區，都在讀入時驗完，後面直接使用。</summary>
    private static void ValidateFiles(MareCharaFileData data, long maxContentLength)
    {
        if(data.Files.Any(f => string.IsNullOrEmpty(f.Hash) || !f.Hash.All(char.IsAsciiHexDigit)))
            throw new InvalidDataException("MCDF contains an invalid file hash");

        if(data.Files.Any(f => f.Length < 0) || data.Files.Sum(f => (long)f.Length) > maxContentLength)
            throw new InvalidDataException("MCDF contains an invalid file length");
    }

    public static void AdvanceReaderToData(BinaryReader reader)
    {
        reader.ReadChars(4);
        var version = reader.ReadByte();
        if(version == 1)
        {
            var length = reader.ReadInt32();
            _ = reader.ReadBytes(length);
        }
    }
}
