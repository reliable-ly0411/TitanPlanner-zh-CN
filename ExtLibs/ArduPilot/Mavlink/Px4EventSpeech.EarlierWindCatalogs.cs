using System.Collections.Generic;

namespace MissionPlanner
{
    internal static partial class Px4EventSpeech
    {
        private const byte Earlier115 = 1 << 0;
        private const byte Earlier1160 = 1 << 1;
        private const byte Earlier1161 = 1 << 2;
        private const byte Earlier1162 = 1 << 3;

        // The three wind events have identical fixed senders in these versions.
        // A verified CRC pair can be shared by more than one exact firmware version.
        private static readonly Dictionary<(uint General, uint Type4), byte> EarlierWindCatalogs =
            new Dictionary<(uint General, uint Type4), byte>
        {
            [(0x08555496, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x08c89dd4, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x0d45dc6a, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x0dfa3abd, 0x16e23469)] = Earlier1160 | Earlier1162,
            [(0x0e3513a0, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0x144a092c, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0x163206c6, 0xf3e97021)] = Earlier115,
            [(0x1c61be11, 0x80605f7f)] = Earlier115,
            [(0x1fd6c012, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x1fdc7e65, 0x05da5006)] = Earlier1160 | Earlier1162,
            [(0x1ff57fd3, 0x80605f7f)] = Earlier115,
            [(0x209dea06, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x21ed6115, 0x06740718)] = Earlier1160,
            [(0x224c74af, 0xf40d1fcf)] = Earlier1160 | Earlier1162,
            [(0x280be63e, 0xa789eba6)] = Earlier115,
            [(0x2e726372, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x2f8844e9, 0xf3e97021)] = Earlier115,
            [(0x3043c58e, 0x06740718)] = Earlier1160 | Earlier1161 | Earlier1162,
            [(0x3199464a, 0x18001ffe)] = Earlier1160 | Earlier1162,
            [(0x3584fc82, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x36b8253f, 0xa789eba6)] = Earlier115,
            [(0x37cb4781, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x3e1cfcb6, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0x4046014e, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x4e46e59f, 0xb9b01b81)] = Earlier115,
            [(0x4fd42189, 0xc9848f04)] = Earlier1160 | Earlier1162,
            [(0x50ce0477, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x527c4ccc, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x52e643e9, 0xa789eba6)] = Earlier115,
            [(0x52f8280e, 0x16e23469)] = Earlier1160 | Earlier1162,
            [(0x53f1d863, 0xa789eba6)] = Earlier115,
            [(0x553bf640, 0xcab34bf5)] = Earlier1160 | Earlier1162,
            [(0x555dd446, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0x575524c4, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0x582cc368, 0xcfab509b)] = Earlier1160 | Earlier1162,
            [(0x5862a7f8, 0xa789eba6)] = Earlier115,
            [(0x5a60c1d5, 0x45e6ff8d)] = Earlier1160 | Earlier1162,
            [(0x5a70f486, 0xca4eb0c4)] = Earlier1160 | Earlier1162,
            [(0x5f8e15f1, 0xd649ce7d)] = Earlier1160 | Earlier1162,
            [(0x606ac711, 0xcb14bf54)] = Earlier1160 | Earlier1162,
            [(0x62bf07e5, 0x06b7726c)] = Earlier1160 | Earlier1162,
            [(0x6416b0c3, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x656ee8b6, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x6ba1d924, 0xa789eba6)] = Earlier115,
            [(0x6beacdfd, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0x73eec853, 0xf3e97021)] = Earlier115,
            [(0x78c8260d, 0xa789eba6)] = Earlier115,
            [(0x79239bc3, 0xca4eb0c4)] = Earlier1160 | Earlier1162,
            [(0x7d2853de, 0xa789eba6)] = Earlier115,
            [(0x7dad25eb, 0xf3e97021)] = Earlier115,
            [(0x816bd4d0, 0xf3e97021)] = Earlier115,
            [(0x81debcf1, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x832414e6, 0xf3e97021)] = Earlier115,
            [(0x84027dc5, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0x846a52ad, 0x26b4c523)] = Earlier1160 | Earlier1162,
            [(0x869fbbd1, 0xa789eba6)] = Earlier115,
            [(0x86e58f3d, 0xa789eba6)] = Earlier115,
            [(0x87498d89, 0xf3e97021)] = Earlier115,
            [(0x894a2c21, 0x80605f7f)] = Earlier115,
            [(0x8cf24a7d, 0x16e23469)] = Earlier1160 | Earlier1162,
            [(0x8fb09db7, 0xf3e97021)] = Earlier115,
            [(0x954208b4, 0x16e23469)] = Earlier1160,
            [(0x97b2393f, 0xd37c5c29)] = Earlier1160 | Earlier1162,
            [(0x9872f2b8, 0xa789eba6)] = Earlier115,
            [(0x9a3f5b66, 0xc854cca5)] = Earlier1160,
            [(0xa05cef40, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0xa44ef221, 0xc9848f04)] = Earlier1160 | Earlier1161 | Earlier1162,
            [(0xa5763595, 0xf3e97021)] = Earlier115,
            [(0xa656b5bc, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0xabb163b6, 0x7186f4dc)] = Earlier1160 | Earlier1162,
            [(0xac3bb7c3, 0xa789eba6)] = Earlier115,
            [(0xaf8e2aed, 0xc5127727)] = Earlier1160 | Earlier1162,
            [(0xb09631a6, 0xf3e97021)] = Earlier115,
            [(0xb13f158f, 0xf3e97021)] = Earlier115,
            [(0xb1e66e4a, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0xb30fffe7, 0x80605f7f)] = Earlier115,
            [(0xb503e571, 0xa789eba6)] = Earlier115,
            [(0xb69bbc6c, 0xa789eba6)] = Earlier115,
            [(0xb99aa152, 0x18001ffe)] = Earlier1160 | Earlier1162,
            [(0xbb770090, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0xbc96dcc6, 0xf3e97021)] = Earlier115,
            [(0xbdaa485e, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0xc6069644, 0xf3e97021)] = Earlier115,
            [(0xc70b46a5, 0xa789eba6)] = Earlier115,
            [(0xc83004ad, 0xa789eba6)] = Earlier115,
            [(0xc847a8a0, 0x18001ffe)] = Earlier1160 | Earlier1162,
            [(0xcc63f2d7, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0xcc745774, 0x7186f4dc)] = Earlier1160 | Earlier1162,
            [(0xcd0ae43d, 0xf3e97021)] = Earlier115,
            [(0xcf05e825, 0xa789eba6)] = Earlier115,
            [(0xd0df9d68, 0xf3e97021)] = Earlier115,
            [(0xd1a54657, 0x16e23469)] = Earlier1160 | Earlier1162,
            [(0xd22584ef, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0xd3ad3c31, 0xf3e97021)] = Earlier115,
            [(0xd5b30e94, 0xa789eba6)] = Earlier115,
            [(0xd89c5201, 0x06740718)] = Earlier1162,
            [(0xd8c4fa8b, 0x503ad1a5)] = Earlier115,
            [(0xdb52080f, 0x3543cfa4)] = Earlier115,
            [(0xdf1c3d5e, 0xc9848f04)] = Earlier1160 | Earlier1161 | Earlier1162,
            [(0xe03e6184, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0xe08c38e8, 0xe80683f8)] = Earlier115,
            [(0xe096e99b, 0x0950154c)] = Earlier115,
            [(0xe167b8a3, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0xe1c4533d, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0xe30eaf05, 0x06740718)] = Earlier1160 | Earlier1161 | Earlier1162,
            [(0xe3ee968a, 0xa789eba6)] = Earlier115,
            [(0xe44b7966, 0x16e23469)] = Earlier1162,
            [(0xe76b6161, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0xe792fcc3, 0x53da07cd)] = Earlier1160 | Earlier1162,
            [(0xe9747b68, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0xea2ce734, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0xeb92d977, 0x18001ffe)] = Earlier1160 | Earlier1162,
            [(0xf0e5ca88, 0x80605f7f)] = Earlier115,
            [(0xf2999fb7, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0xf2ffae64, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0xf52ed1fe, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0xf58aa623, 0x8a7baf02)] = Earlier1162,
            [(0xf700499c, 0xa789eba6)] = Earlier115,
            [(0xf74deafb, 0xf3e97021)] = Earlier115,
            [(0xf8067d6b, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0xf8d6ce29, 0x06740718)] = Earlier1160 | Earlier1162,
            [(0xf8fa3185, 0x8a7baf02)] = Earlier1160 | Earlier1162,
            [(0xfdb354b0, 0xc5127727)] = Earlier1160 | Earlier1162,
        };

        private static bool IsReviewedEarlierWindCatalog(uint release, string hash, Px4EventCatalog catalog)
        {
            if (!EarlierWindCatalogs.TryGetValue((catalog.GeneralCrc, catalog.Type4Crc), out var releases))
                return false;

            switch (release)
            {
                case 0x010f00ff:
                    return hash == "00-00-00-78-B6-63-E7-30" && (releases & Earlier115) != 0;
                case 0x011000ff:
                    return hash == "00-00-00-57-91-53-A3-6E" && (releases & Earlier1160) != 0;
                case 0x011001ff:
                    return hash == "00-00-00-79-12-20-CB-94" && (releases & Earlier1161) != 0;
                case 0x011002ff:
                    return hash == "00-00-00-FC-5F-45-F0-54" && (releases & Earlier1162) != 0;
                default:
                    return false;
            }
        }
    }
}
