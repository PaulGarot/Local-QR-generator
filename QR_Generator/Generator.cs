using System.Text;

namespace QR_Generator
{
    /// <summary>
    /// Specifies the error correction level for QR codes.
    /// <list type="bullet">L - Low (7% of codewords can be restored)</list>
    /// <list type="bullet">M - Medium (15% of codewords can be restored)</list>
    /// <list type="bullet">Q - Quartile (25% of codewords can be restored)</list>
    /// <list type="bullet">H - High (30% of codewords can be restored)</list>
    /// </summary>
    public enum EccLevel
    {
        L
        ,M
        ,Q
        ,H
    }

    /// <summary>
    /// Class responsible for generating QR codes from input strings.
    /// </summary>
    public static class Generator
    {
        /// <summary>
        /// Maximum QR code version supported by this generator.
        /// </summary>
        public static int MaxVersion => QrVersion.Versions.Max(x => x.VersionNumber);

        /// <summary>
        /// Maximum byte capacity for the highest QR code version with ECC level L.
        /// </summary>
        public static int MaxByteCapacity => GetMaxByteCapacity(EccLevel.L);

        /// <summary>
        /// Gets the maximum byte capacity for a given <see cref="EccLevel"/>.
        /// </summary>
        /// <param name="eccLevel">selected <see cref="EccLevel"/></param>
        /// <returns>the maximum byte capacity</returns>
        public static int GetMaxByteCapacity(EccLevel eccLevel)
        {
            int maxVersionDataCodewords = QrVersion.Versions
                .Where(v => v.VersionNumber == MaxVersion && v.ErrorCorrectionLevel == eccLevel)
                .Select(x => x.DataCodewords)
                .Single();
            return maxVersionDataCodewords - 2;
        }

        /// <summary>
        /// Generates a QR code matrix for the given input string using the default <see cref="EccLevel"/> (L).
        /// </summary>
        /// <param name="input">input string to encode</param>
        /// <returns>the generated matrix</returns>
        /// <exception cref="ArgumentException">thrown if input is null, empty, or too long</exception>
        public static bool[,] Generate(string input)
            => Generate(input, EccLevel.L);

        /// <inheritdoc cref="Generate(string)"/>
        /// <param name="eccLevel">selected <see cref="EccLevel"/></param>
        public static bool[,] Generate(string input, EccLevel eccLevel)
        {
            if (string.IsNullOrEmpty(input))
                throw new ArgumentException("Input cannot be empty", nameof(input));

            byte[] utf8Bytes = Encoding.UTF8.GetBytes(input);

            QrVersion? version = QrVersion.ChooseForUtf8ByteCount(utf8Bytes.Length, eccLevel)
                ?? throw new ArgumentException($"Input too long for version 1–{MaxVersion}, ECC {eccLevel}", nameof(input));
            byte[] dataCodewords = EncodeData(utf8Bytes, version);
            byte[] fullCodewords = ReedSolomonBlocks.EncodeBlocks(dataCodewords, version);

            Module[,] baseMatrix = MatrixBuilder.BuildBaseMatrix(version);
            Module[,] dataMatrix = MatrixBuilder.PlaceData(baseMatrix, fullCodewords);

            return MaskSelector.ApplyBestMask(dataMatrix, version);
        }

        private static byte[] EncodeData(byte[] utf8Bytes, QrVersion version)
        {
            var bits = new BitBuffer();

            bits.Append(0b0100, 4);
            bits.Append(utf8Bytes.Length, 8);

            foreach (byte b in utf8Bytes)
                bits.Append(b, 8);

            bits.Append(0, 4);

            while (bits.Length % 8 != 0)
                bits.AppendBit(false);

            byte[] data = bits.ToByteArray();

            if (data.Length > version.DataCodewords)
                throw new ArgumentException("Input too long for selected QR version", nameof(utf8Bytes));

            byte[] padded = new byte[version.DataCodewords];
            Array.Copy(data, padded, data.Length);

            byte[] padSeq = [0xEC, 0x11];
            int padIndex = 0;

            for (int i = data.Length; i < padded.Length; i++)
            {
                padded[i] = padSeq[padIndex];
                padIndex ^= 1;
            }

            return padded;
        }
    }

    /// <summary>
    /// Represents a specific QR code version, including its size, error correction level, and data capacity.
    /// </summary>
    public sealed class QrVersion
    {
        /// <summary>
        /// Getter for the version number of the QR code (1–40).
        /// </summary>
        public int VersionNumber { get; }

        /// <summary>
        /// Getter for the error correction level of the QR code (L, M, Q, H).
        /// </summary>
        public EccLevel ErrorCorrectionLevel { get; }

        /// <summary>
        /// Getter for the size of the QR code matrix (number of modules per side).
        /// </summary>
        public int Size { get; }

        /// <summary>
        /// Getter for the number of data codewords available for encoding data in this QR code version.
        /// </summary>
        public int DataCodewords { get; }

        /// <summary>
        /// Getter for the number of error correction codewords per block in this QR code version.
        /// </summary>
        public int EccCodewordsPerBlock { get; }

        /// <summary>
        /// Getter for the number of blocks in this QR code version, which is determined by the length of the BlockDataCodewords array.
        /// </summary>
        public int NumBlocks { get; }

        /// <summary>
        /// Getter for the array of data codewords per block in this QR code version. Each element represents the number of data codewords in a specific block.
        /// </summary>
        public int[] BlockDataCodewords { get; }

        /// <summary>
        /// Getter for the array of alignment pattern centers in this QR code version. Each element represents the row or column index of an alignment pattern center.
        /// </summary>
        public int[] AlignmentPatternCenters { get; }

        /// <summary>
        /// public contruction is delegated to <see cref="ChooseForUtf8ByteCount"/>
        /// </summary>
        private QrVersion(
            int versionNumber,
            EccLevel eccLevel,
            int size,
            int dataCodewords,
            int eccCodewordsPerBlock,
            int[] blockDataCodewords,
            int[] alignmentPatternCenters)
        {
            VersionNumber = versionNumber;
            ErrorCorrectionLevel = eccLevel;
            Size = size;
            DataCodewords = dataCodewords;
            EccCodewordsPerBlock = eccCodewordsPerBlock;
            BlockDataCodewords = blockDataCodewords;
            NumBlocks = blockDataCodewords.Length;
            AlignmentPatternCenters = alignmentPatternCenters;
        }

        /// <summary>
        /// List of all QR code versions currently supported with their corresponding error correction levels, sizes, data capacities, and alignment pattern centers.
        /// Numbers are taken from https://www.thonky.com/qr-code-tutorial/error-correction-table
        /// </summary>
        public static readonly QrVersion[] Versions =
        [                                                     
            new(1, EccLevel.L, 21, 19, 7,    [19],             []),
            new(1, EccLevel.Q, 21, 13, 13,   [13],             []),
            new(1, EccLevel.M, 21, 16, 10,   [16],             []),
            new(1, EccLevel.H, 21, 9, 17,    [9],              []),
                                                               
            new(2, EccLevel.L, 25, 34, 10,   [34],             [6, 18]),
            new(2, EccLevel.M, 25, 28, 16,   [28],             [6, 18]),
            new(2, EccLevel.Q, 25, 22, 22,   [22],             [6, 18]),
            new(2, EccLevel.H, 25, 16, 28,   [16],             [6, 18]),
                                                               
            new(3, EccLevel.L, 29, 55, 15,   [55],             [6, 22]),
            new(3, EccLevel.M, 29, 44, 26,   [44],             [6, 22]),
            new(3, EccLevel.Q, 29, 34, 18,   [17, 17],         [6, 22]),
            new(3, EccLevel.H, 29, 26, 22,   [13, 13],         [6, 22]),
                                                               
            new(4, EccLevel.L, 33, 80, 20,   [80],             [6, 26]),
            new(4, EccLevel.M, 33, 64, 18,   [32, 32],         [6, 26]),
            new(4, EccLevel.Q, 33, 48, 26,   [24, 24],         [6, 26]),
            new(4, EccLevel.H, 33, 36, 16,   [9, 9, 9, 9],     [6, 26]),
                                                                
            new(5, EccLevel.L, 37, 108, 26,  [108],            [6, 30]),
            new(5, EccLevel.M, 37, 86, 24,   [43, 43],         [6, 30]),
            new(5, EccLevel.Q, 37, 62, 18,   [15, 15, 16, 16], [6, 30]),
            new(5, EccLevel.H, 37, 46, 22,   [11, 11, 12, 12], [6, 30])
        ];

        /// <summary>
        /// Selects the smallest <see cref="QrVersion"/> capable of encoding the specified number of UTF-8 bytes at the <see cref="EccLevel"/>
        /// </summary>
        /// <param name="byteCount">The number of UTF-8 bytes to encode.</param>
        /// <param name="eccLevel">The error correction level for the QR code.</param>
        /// <returns>A suitable <see cref="QrVersion"/> if available; otherwise, null.</returns>
        public static QrVersion? ChooseForUtf8ByteCount(int byteCount, EccLevel eccLevel)
        {
            foreach (QrVersion version in Versions)
            {
                if (version.ErrorCorrectionLevel == eccLevel && version.CanEncodeUtf8ByteCount(byteCount))
                    return version;
            }

            return null;
        }

        /// <summary>
        /// Determines whether the specified number of bytes can be encoded in UTF-8 format within the available data codewords.
        /// </summary>
        /// <param name="byteCount">The number of bytes to evaluate for UTF-8 encoding.</param>
        /// <returns>true if the byte count can be encoded; otherwise, false.</returns>
        public bool CanEncodeUtf8ByteCount(int byteCount)
        {
            // The number of bits needed is calculated as follows:
            // 4 bits for the mode indicator (0100 for byte mode), and 8 bits for the character count indicator (for versions 1-9),
            // plus 8 bits for each byte of data, and an additional 4 bits for the terminator.
            int bitsNeeded = 4 + 8 + (byteCount * 8) + 4;
            int bytesNeeded = (bitsNeeded + 7) / 8;

            return bytesNeeded <= DataCodewords;
        }
    }

    /// <summary>
    /// Provides a buffer for storing bits and converting them to a byte array.
    /// </summary>
    public sealed class BitBuffer
    {
        private readonly List<bool> bits = [];

        /// <summary>
        /// Getter for the current length of the bit buffer in bits.
        /// </summary>
        public int Length => bits.Count;

        /// <summary>
        /// Appends the specified value to the bit buffer using the specified number of bits.
        /// </summary>
        /// <param name="value"></param>
        /// <param name="bitCount"></param>
        public void Append(int value, int bitCount)
        {
            for (int i = bitCount - 1; i >= 0; i--)
                bits.Add(((value >> i) & 1) == 1);
        }

        /// <summary>
        /// Appends a single bit to the bit buffer.
        /// </summary>
        /// <param name="bit">bit value</param>
        public void AppendBit(bool bit) => bits.Add(bit);

        /// <summary>
        /// Returns the contents of the bit buffer as a byte array.
        /// </summary>
        /// <returns>the byte array</returns>
        public byte[] ToByteArray()
        {
            int len = (bits.Count + 7) / 8;
            byte[] arr = new byte[len];

            for (int i = 0; i < bits.Count; i++)
            {
                if (bits[i])
                    arr[i / 8] |= (byte)(1 << (7 - (i % 8)));
            }

            return arr;
        }
    }

    /// <summary>
    /// Provides methods for encoding data into Reed-Solomon blocks for QR code error correction.
    /// </summary>
    /// <remarks>Supports partitioning input data and generating error correction codewords according to the specified <see cref="QrVersion"/>.</remarks>
    public static class ReedSolomonBlocks
    {
        /// <summary>
        /// Encodes input data into interleaved data and error correction blocks for QR code generation.
        /// </summary>
        /// <param name="data">The byte array containing the data codewords to encode.</param>
        /// <param name="v">The <see cref="QrVersion"/> specifying block and error correction parameters.</param>
        /// <returns>A byte array containing the interleaved data and error correction codewords.</returns>
        /// <exception cref="ArgumentException">Thrown when the length of data does not match the expected number of data codewords for the specified <see cref="QrVersion"/>.</exception>
        public static byte[] EncodeBlocks(byte[] data, QrVersion v)
        {
            if (data.Length != v.DataCodewords)
                throw new ArgumentException("Unexpected data codewords length.", nameof(data));

            byte[][] dataBlocks = new byte[v.NumBlocks][];
            byte[][] eccBlocks = new byte[v.NumBlocks][];

            int offset = 0;
            for (int i = 0; i < v.NumBlocks; i++)
            {
                int blockLength = v.BlockDataCodewords[i];
                dataBlocks[i] = new byte[blockLength];
                Array.Copy(data, offset, dataBlocks[i], 0, blockLength);
                offset += blockLength;

                eccBlocks[i] = ReedSolomon.Compute(dataBlocks[i], v.EccCodewordsPerBlock);
            }

            var result = new List<byte>(v.DataCodewords + (v.NumBlocks * v.EccCodewordsPerBlock));

            int maxDataLen = 0;
            for (int i = 0; i < dataBlocks.Length; i++)
                maxDataLen = Math.Max(maxDataLen, dataBlocks[i].Length);

            for (int i = 0; i < maxDataLen; i++)
            {
                for (int b = 0; b < dataBlocks.Length; b++)
                {
                    if (i < dataBlocks[b].Length)
                        result.Add(dataBlocks[b][i]);
                }
            }

            int maxEccLen = v.EccCodewordsPerBlock;
            for (int i = 0; i < maxEccLen; i++)
            {
                for (int b = 0; b < eccBlocks.Length; b++)
                    result.Add(eccBlocks[b][i]);
            }

            return [.. result];
        }
    }

    /// <summary>
    /// Provides methods for encoding and decoding data using Reed-Solomon error correction.
    /// </summary>
    public static class ReedSolomon
    {
        private const int PrimitivePolynomial = 0x11D;
        private static readonly byte[] Exp = new byte[512];
        private static readonly byte[] Log = new byte[256];
        private static readonly Dictionary<int, byte[]> GeneratorCache = [];

        static ReedSolomon()
        {
            int x = 1;

            for (int i = 0; i < 255; i++)
            {
                Exp[i] = (byte)x;
                Log[x] = (byte)i;
                x <<= 1;
                if (x >= 0x100)
                    x ^= PrimitivePolynomial;
            }

            for (int i = 255; i < Exp.Length; i++)
                Exp[i] = Exp[i - 255];
        }

        /// <summary>
        /// Computes the error correction code (ECC) for the specified data using the given number of ECC bytes.
        /// </summary>
        /// <param name="data">The input data for which to generate the ECC.</param>
        /// <param name="eccCount">The number of ECC bytes to generate.</param>
        /// <returns>A byte array containing the computed ECC.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if ecc count is negative or zero.</exception>
        public static byte[] Compute(byte[] data, int eccCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(eccCount);

            byte[] generator = GetGeneratorPolynomial(eccCount);
            byte[] ecc = new byte[eccCount];

            foreach (byte dataByte in data)
            {
                byte factor = (byte)(dataByte ^ ecc[0]);

                Array.Copy(ecc, 1, ecc, 0, eccCount - 1);
                ecc[eccCount - 1] = 0;

                if (factor == 0)
                    continue;

                for (int i = 0; i < eccCount; i++)
                    ecc[i] ^= Multiply(generator[i + 1], factor);
            }

            return ecc;
        }

        private static byte[] GetGeneratorPolynomial(int eccCount)
        {
            if (GeneratorCache.TryGetValue(eccCount, out byte[]? cached))
                return cached;

            byte[] generator = [1];

            for (int i = 0; i < eccCount; i++)
            {
                byte[] term = [1, Exp[i]];
                generator = MultiplyPolynomials(generator, term);
            }

            GeneratorCache[eccCount] = generator;
            return generator;
        }

        private static byte[] MultiplyPolynomials(byte[] left, byte[] right)
        {
            byte[] result = new byte[left.Length + right.Length - 1];

            for (int i = 0; i < left.Length; i++)
            {
                for (int j = 0; j < right.Length; j++)
                    result[i + j] ^= Multiply(left[i], right[j]);
            }

            return result;
        }

        private static byte Multiply(byte a, byte b)
        {
            if (a == 0 || b == 0)
                return 0;

            int logSum = Log[a] + Log[b];
            return Exp[logSum % 255];
        }
    }

    /// <summary>
    /// Provides methods for constructing and manipulating QR code matrices.
    /// </summary>
    public static class MatrixBuilder
    {
        /// <summary>
        /// Constructs the base matrix for a specified <see cref="QrVersion"/>, including finder patterns, separators, timing patterns, alignment patterns, format information areas, 
        /// and the dark module.
        /// </summary>
        /// <param name="v">The <see cref="QrVersion"/> that determines the matrix size and structure.</param>
        /// <returns>A two-dimensional array representing the initialized base matrix for the QR code.</returns>
        public static Module[,] BuildBaseMatrix(QrVersion v)
        {
            int size = v.Size;
            var m = new Module[size, size];

            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                    m[r, c] = new Module();
            }

            PlaceFinders(m, v);
            PlaceSeparators(m, v);
            PlaceTiming(m, v);
            PlaceAlignmentPatterns(m, v);
            ReserveFormatInfo(m, v);
            PlaceDarkModule(m, v);

            return m;
        }

        private static void ReserveFormatInfo(Module[,] m, QrVersion v)
        {
            int size = v.Size;

            for (int c = 0; c <= 5; c++)
                m[8, c].IsFunction = true;

            m[8, 7].IsFunction = true;
            m[8, 8].IsFunction = true;
            m[7, 8].IsFunction = true;

            for (int r = 0; r <= 5; r++)
                m[r, 8].IsFunction = true;

            for (int c = size - 8; c < size; c++)
                m[8, c].IsFunction = true;

            for (int r = size - 7; r < size; r++)
                m[r, 8].IsFunction = true;
        }

        public static Module[,] PlaceData(Module[,] matrix, byte[] codewords)
        {
            int size = matrix.GetLength(0);
            int bitIndex = 0;
            int totalBits = codewords.Length * 8;

            int col = size - 1;
            int dir = -1;

            bool GetBit(int index)
            {
                if (index >= totalBits)
                    return false;

                return (codewords[index / 8] & (1 << (7 - (index % 8)))) != 0;
            }

            while (col > 0)
            {
                if (col == 6)
                    col--;

                for (int i = 0; i < size; i++)
                {
                    int r = (dir == -1) ? (size - 1 - i) : i;

                    for (int c = col; c >= col - 1; c--)
                    {
                        Module mod = matrix[r, c];
                        if (mod.IsFunction)
                            continue;

                        mod.Value = GetBit(bitIndex++);
                        mod.IsData = true;
                    }
                }

                col -= 2;
                dir = -dir;
            }

            return matrix;
        }

        private static void PlaceDarkModule(Module[,] m, QrVersion v)
        {
            int row = 4 * v.VersionNumber + 9;
            int col = 8;

            if (row < m.GetLength(0))
            {
                m[row, col].Value = true;
                m[row, col].IsFunction = true;
            }
        }

        private static void PlaceFinders(Module[,] m, QrVersion v)
        {
            int size = v.Size;
            PlaceFinder(m, 0, 0);
            PlaceFinder(m, 0, size - 7);
            PlaceFinder(m, size - 7, 0);
        }

        private static void PlaceFinder(Module[,] m, int r, int c)
        {
            for (int i = 0; i < 7; i++)
            {
                for (int j = 0; j < 7; j++)
                {
                    bool val = i == 0 || i == 6 || j == 0 || j == 6 || (i >= 2 && i <= 4 && j >= 2 && j <= 4);
                    Module mod = m[r + i, c + j];
                    mod.Value = val;
                    mod.IsFunction = true;
                }
            }
        }

        private static void PlaceSeparators(Module[,] m, QrVersion v)
        {
            int size = v.Size;

            DrawSeparator(m, 0, 0);
            DrawSeparator(m, 0, size - 7);
            DrawSeparator(m, size - 7, 0);
        }

        private static void DrawSeparator(Module[,] m, int r, int c)
        {
            for (int j = -1; j <= 7; j++)
                MarkSeparator(m, r - 1, c + j);

            for (int j = -1; j <= 7; j++)
                MarkSeparator(m, r + 7, c + j);

            for (int i = -1; i <= 7; i++)
                MarkSeparator(m, r + i, c - 1);

            for (int i = -1; i <= 7; i++)
                MarkSeparator(m, r + i, c + 7);
        }

        private static void MarkSeparator(Module[,] m, int r, int c)
        {
            if (r < 0 || c < 0 || r >= m.GetLength(0) || c >= m.GetLength(1))
                return;

            m[r, c].Value = false;
            m[r, c].IsFunction = true;
        }

        private static void PlaceTiming(Module[,] m, QrVersion v)
        {
            int size = v.Size;

            for (int i = 8; i < size - 8; i++)
            {
                bool value = i % 2 == 0;

                m[6, i].Value = value;
                m[6, i].IsFunction = true;

                m[i, 6].Value = value;
                m[i, 6].IsFunction = true;
            }
        }

        private static void PlaceAlignmentPatterns(Module[,] m, QrVersion v)
        {
            if (v.AlignmentPatternCenters.Length == 0)
                return;

            int size = v.Size;

            foreach (int rowCenter in v.AlignmentPatternCenters)
            {
                foreach (int colCenter in v.AlignmentPatternCenters)
                {
                    if (OverlapsFinderArea(rowCenter, colCenter, size))
                        continue;

                    PlaceAlignmentPattern(m, rowCenter, colCenter);
                }
            }
        }

        private static bool OverlapsFinderArea(int rowCenter, int colCenter, int size)
        {
            return (rowCenter <= 7 && colCenter <= 7)
                || (rowCenter <= 7 && colCenter >= size - 8)
                || (rowCenter >= size - 8 && colCenter <= 7);
        }

        private static void PlaceAlignmentPattern(Module[,] m, int rowCenter, int colCenter)
        {
            for (int dr = -2; dr <= 2; dr++)
            {
                for (int dc = -2; dc <= 2; dc++)
                {
                    int r = rowCenter + dr;
                    int c = colCenter + dc;

                    bool val = Math.Abs(dr) == 2 || Math.Abs(dc) == 2 || (dr == 0 && dc == 0);
                    m[r, c].Value = val;
                    m[r, c].IsFunction = true;
                }
            }
        }
    }

    /// <summary>
    /// Represents a single module (cell) in the QR code matrix, including its value and whether it is part of a function pattern or data.
    /// </summary>
    public class Module
    {
        /// <summary>
        /// Property indicating whether the module is filled or not.
        /// </summary>
        public bool Value { get; set; }

        /// <summary>
        /// Property indicating whether the module is part of a function pattern (finder, timing, alignment, etc.) or data.
        /// </summary>
        public bool IsFunction { get; set; }

        /// <summary>
        /// Property indicating whether the module is part of the data area or not.
        /// </summary>
        public bool IsData { get; set; }
    }

    /// <summary>
    /// Provides methods for selecting the optimal mask for a QR code matrix to minimize visual artifacts and improve scan reliability.
    /// </summary>
    public static class MaskSelector
    {
        /// <summary>
        /// Applies all QR code masks to the specified matrix and returns the matrix with the mask yielding the lowest penalty score.
        /// </summary>
        /// <param name="matrix">The QR code module matrix to evaluate.</param>
        /// <param name="v">The QR code version information.</param>
        /// <returns>A boolean matrix representing the QR code with the optimal mask applied.</returns>
        /// <exception cref="InvalidOperationException">Thrown when no suitable QR mask can be selected.</exception>
        /// <exception cref="NotSupportedException">Thrown when an unsupported <see cref="EccLevel"/> is encountered.</exception>
        public static bool[,] ApplyBestMask(Module[,] matrix, QrVersion v)
        {
            bool[,]? best = null;
            int bestScore = int.MaxValue;

            for (int mask = 0; mask < 8; mask++)
            {
                bool[,] candidate = ApplyMask(matrix, mask);
                AddFormatInfo(candidate, v, mask);

                int score = PenaltyScore(candidate);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best ?? throw new InvalidOperationException("Unable to select a QR mask.");
        }

        private static bool[,] ApplyMask(Module[,] matrix, int mask)
        {
            int size = matrix.GetLength(0);
            var result = new bool[size, size];

            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    Module mod = matrix[r, c];
                    bool value = mod.Value;

                    if (mod.IsData)
                        value ^= MaskPattern(mask, r, c);

                    result[r, c] = value;
                }
            }

            return result;
        }

        private static bool MaskPattern(int mask, int r, int c)
        {
            bool res = mask switch
            {
                0 => ((r + c) % 2) == 0,
                1 => (r % 2) == 0,
                2 => (c % 3) == 0,
                3 => ((r + c) % 3) == 0,
                4 => ((r / 2 + c / 3) % 2) == 0,
                5 => ((r * c) % 2 + (r * c) % 3) == 0,
                6 => (((r * c) % 2 + (r * c) % 3) % 2) == 0,
                7 => (((r + c) % 2 + (r * c) % 3) % 2) == 0,
                _ => false
            };

            return res;
        }

        private static void AddFormatInfo(bool[,] m, QrVersion v, int mask)
        {
            int formatBits = GetFormatBits(v.ErrorCorrectionLevel, mask);
            int size = v.Size;

            for (int i = 0; i < 6; i++)
                m[8, i] = GetBit(formatBits, 14 - i);

            m[8, 7] = GetBit(formatBits, 8);
            m[8, 8] = GetBit(formatBits, 7);
            m[7, 8] = GetBit(formatBits, 6);

            for (int i = 0; i < 6; i++)
                m[5 - i, 8] = GetBit(formatBits, 5 - i);

            for (int i = 0; i < 8; i++)
                m[8, size - 1 - i] = GetBit(formatBits, i);

            for (int i = 8; i < 15; i++)
                m[size - 15 + i, 8] = GetBit(formatBits, i);
        }

        private static bool GetBit(int value, int bitIndex)
        {
            return ((value >> bitIndex) & 1) == 1;
        }

        private static int GetFormatBits(EccLevel eccLevel, int mask)
        {
            int eccBits = eccLevel switch
            {
                EccLevel.L => 0b01,
                EccLevel.M => 0b00,
                EccLevel.Q => 0b11,
                EccLevel.H => 0b10,
                _ => throw new NotSupportedException("Unsupported ECC level.")
            };

            int raw = (eccBits << 3) | mask;

            int value = raw << 10;
            const int poly = 0b10100110111;

            for (int i = 14; i >= 10; i--)
            {
                if (((value >> i) & 1) != 0)
                    value ^= poly << (i - 10);
            }

            return ((raw << 10) | (value & 0x3FF)) ^ 0x5412;
        }

        private static int PenaltyScore(bool[,] m)
        {
            int size = m.GetLength(0);
            int score = 0;

            for (int r = 0; r < size; r++)
            {
                int runColor = -1;
                int runLength = 0;

                for (int c = 0; c < size; c++)
                {
                    int color = m[r, c] ? 1 : 0;

                    if (color == runColor)
                    {
                        runLength++;
                    }
                    else
                    {
                        if (runLength >= 5)
                            score += 3 + (runLength - 5);

                        runColor = color;
                        runLength = 1;
                    }
                }

                if (runLength >= 5)
                    score += 3 + (runLength - 5);
            }

            for (int c = 0; c < size; c++)
            {
                int runColor = -1;
                int runLength = 0;

                for (int r = 0; r < size; r++)
                {
                    int color = m[r, c] ? 1 : 0;

                    if (color == runColor)
                    {
                        runLength++;
                    }
                    else
                    {
                        if (runLength >= 5)
                            score += 3 + (runLength - 5);

                        runColor = color;
                        runLength = 1;
                    }
                }

                if (runLength >= 5)
                    score += 3 + (runLength - 5);
            }

            for (int r = 0; r < size - 1; r++)
            {
                for (int c = 0; c < size - 1; c++)
                {
                    bool v = m[r, c];
                    if (m[r + 1, c] == v && m[r, c + 1] == v && m[r + 1, c + 1] == v)
                        score += 3;
                }
            }

            return score;
        }
    }
}