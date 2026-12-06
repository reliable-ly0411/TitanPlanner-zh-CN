using System.Collections.Generic;

namespace MissionPlanner
{
    internal static partial class Px4EventDisplay
    {
        private enum CatalogReview { V117, V118 }

        // Pairs are extracted from stock PX4 release assets: 1.17.0 d6f12ad1 and 1.18.0 935addf1.
        // Aliases reuse only matching component 1 descriptors. Board-specific definitions are listed separately.
        private static readonly Dictionary<(uint General, uint Type4), CatalogReview> CatalogReviews =
            new Dictionary<(uint General, uint Type4), CatalogReview>
        {
            // v1.17.0
            [(0x019d69cc, 0xcd537f73)] = CatalogReview.V117,
            [(0x01d8f54d, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x022b5a73, 0x7e9d5760)] = CatalogReview.V117,
            [(0x048557a8, 0xe43faa0b)] = CatalogReview.V117,
            [(0x05a10641, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x05b675d1, 0xcd537f73)] = CatalogReview.V117,
            [(0x0977a56a, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x10600d87, 0xd2039ea1)] = CatalogReview.V117,
            [(0x12e5e780, 0xa024c99f)] = CatalogReview.V117,
            [(0x19ae78f1, 0x6ed05a39)] = CatalogReview.V117,
            [(0x1ab401c9, 0x133da601)] = CatalogReview.V117,
            [(0x1b4f88d7, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x204d244d, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x24bc32b6, 0xe43faa0b)] = CatalogReview.V117,
            [(0x26638f06, 0xe43faa0b)] = CatalogReview.V117,
            [(0x2971972a, 0x0451f660)] = CatalogReview.V117,
            [(0x2d33a937, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x2fd0b466, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x319fd0a0, 0x481b5676)] = CatalogReview.V117,
            [(0x370b92be, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x388f06b6, 0xcb4c05b2)] = CatalogReview.V117,
            [(0x393da56b, 0x42c1a45c)] = CatalogReview.V117,
            [(0x39f2026d, 0xa024c99f)] = CatalogReview.V117,
            [(0x3fb14fc4, 0xcd537f73)] = CatalogReview.V117,
            [(0x43776105, 0xe43faa0b)] = CatalogReview.V117,
            [(0x43868a79, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x4387ef99, 0x9eb03547)] = CatalogReview.V117,
            [(0x4aef6b91, 0x10282e98)] = CatalogReview.V117,
            [(0x5470a933, 0xcd537f73)] = CatalogReview.V117,
            [(0x57ab97a1, 0x6ed05a39)] = CatalogReview.V117,
            [(0x58c2658d, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x5a2c2555, 0xe43faa0b)] = CatalogReview.V117,
            [(0x5a8de652, 0xe43faa0b)] = CatalogReview.V117,
            [(0x5d41e8e8, 0x7e9d5760)] = CatalogReview.V117,
            [(0x61af76d1, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x62d5c909, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x64a030d7, 0x92e0bcb5)] = CatalogReview.V117,
            [(0x64c09d44, 0x6ed05a39)] = CatalogReview.V117,
            [(0x670fac90, 0xbe5cfbca)] = CatalogReview.V117,
            [(0x69e805ac, 0x04012fea)] = CatalogReview.V117,
            [(0x6b2c37c2, 0xe43faa0b)] = CatalogReview.V117,
            [(0x6ca40d80, 0x15051bf7)] = CatalogReview.V117,
            [(0x6cdac2d3, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x6d74e197, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x6df189a9, 0xdf6bb4e9)] = CatalogReview.V117,
            [(0x7032c918, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x70ef1877, 0xa024c99f)] = CatalogReview.V117,
            [(0x727fa51e, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x74488aa7, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x7547c97b, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x7558baad, 0xe43faa0b)] = CatalogReview.V117,
            [(0x775bc70f, 0xe43faa0b)] = CatalogReview.V117,
            [(0x789faddb, 0x9eb03547)] = CatalogReview.V117,
            [(0x7a78777b, 0x9eb03547)] = CatalogReview.V117,
            [(0x87931c87, 0xe43faa0b)] = CatalogReview.V117,
            [(0x8c0d7f86, 0x10282e98)] = CatalogReview.V117,
            [(0x8e0ecbd1, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x92191986, 0xa5ede7f1)] = CatalogReview.V117,
            [(0x96b37f97, 0xcd537f73)] = CatalogReview.V117,
            [(0x99dac069, 0xe43faa0b)] = CatalogReview.V117,
            [(0x9c33fc23, 0xe43faa0b)] = CatalogReview.V117,
            [(0xa1dd1c1f, 0xd4ee13ef)] = CatalogReview.V117,
            [(0xa468fb87, 0x10282e98)] = CatalogReview.V117,
            [(0xaafa5f57, 0xa024c99f)] = CatalogReview.V117,
            [(0xaf30b4cc, 0x6c0744e4)] = CatalogReview.V117,
            [(0xb4694598, 0xe071478b)] = CatalogReview.V117,
            [(0xb716ab19, 0xa5ede7f1)] = CatalogReview.V117,
            [(0xba8c3a56, 0xa024c99f)] = CatalogReview.V117,
            [(0xc06e8361, 0x99a960b3)] = CatalogReview.V117,
            [(0xc1c88126, 0xa5ede7f1)] = CatalogReview.V117,
            [(0xc26c836d, 0xa024c99f)] = CatalogReview.V117,
            [(0xc2df0136, 0xe43faa0b)] = CatalogReview.V117,
            [(0xc3f69584, 0xe43faa0b)] = CatalogReview.V117,
            [(0xc5e78d37, 0xe43faa0b)] = CatalogReview.V117,
            [(0xc8d5ac49, 0xa024c99f)] = CatalogReview.V117,
            [(0xcfc7c9c8, 0x10282e98)] = CatalogReview.V117,
            [(0xd0d5e915, 0xa024c99f)] = CatalogReview.V117,
            [(0xd5b66631, 0xe43faa0b)] = CatalogReview.V117,
            [(0xdfbad8ca, 0xbe5cfbca)] = CatalogReview.V117,
            [(0xe147dd7c, 0xcb4c05b2)] = CatalogReview.V117,
            [(0xe16029fc, 0xa5ede7f1)] = CatalogReview.V117,
            [(0xe7671bd9, 0xaf82ed75)] = CatalogReview.V117,
            [(0xed383f03, 0xdf6bb4e9)] = CatalogReview.V117,
            [(0xeef65a80, 0xe43faa0b)] = CatalogReview.V117,
            [(0xf05b9e9c, 0xa5ede7f1)] = CatalogReview.V117,
            [(0xf23068d0, 0xe43faa0b)] = CatalogReview.V117,
            [(0xf2502f50, 0xa5ede7f1)] = CatalogReview.V117,
            [(0xf54ecaa9, 0x9eb03547)] = CatalogReview.V117,
            [(0xf5cbe394, 0xd4ee13ef)] = CatalogReview.V117,
            [(0xf629bb83, 0x267338cf)] = CatalogReview.V117,
            [(0xfa5ee118, 0xa5ede7f1)] = CatalogReview.V117,
            // v1.18.0
            [(0x01c52ea4, 0xa983c06a)] = CatalogReview.V118,
            [(0x06c10e53, 0x3b268c4e)] = CatalogReview.V118,
            [(0x06c88b34, 0xa40dde06)] = CatalogReview.V118,
            [(0x07924f27, 0x463de98b)] = CatalogReview.V118,
            [(0x07a3b852, 0xa983c06a)] = CatalogReview.V118,
            [(0x08209a90, 0xa983c06a)] = CatalogReview.V118,
            [(0x093a1c89, 0xdc89d8d3)] = CatalogReview.V118,
            [(0x0ef28988, 0xa983c06a)] = CatalogReview.V118,
            [(0x170cf49d, 0xe9f28907)] = CatalogReview.V118,
            [(0x1790acc7, 0x6920eaa6)] = CatalogReview.V118,
            [(0x1a04c326, 0xa983c06a)] = CatalogReview.V118,
            [(0x21903a56, 0x463de98b)] = CatalogReview.V118,
            [(0x234f34c9, 0x29908091)] = CatalogReview.V118,
            [(0x25f924a9, 0x9293375e)] = CatalogReview.V118,
            [(0x27222153, 0x463de98b)] = CatalogReview.V118,
            [(0x286e968d, 0x26c1658e)] = CatalogReview.V118,
            [(0x29e5b672, 0xa983c06a)] = CatalogReview.V118,
            [(0x29f4a9d7, 0xd59e5f61)] = CatalogReview.V118,
            [(0x2ae21092, 0xaac885eb)] = CatalogReview.V118,
            [(0x2dd958f0, 0x99dd4915)] = CatalogReview.V118,
            [(0x2efdcae2, 0xa983c06a)] = CatalogReview.V118,
            [(0x344ab729, 0xa983c06a)] = CatalogReview.V118,
            [(0x34817e3a, 0xa983c06a)] = CatalogReview.V118,
            [(0x3553c52d, 0x463de98b)] = CatalogReview.V118,
            [(0x3604a73b, 0x463de98b)] = CatalogReview.V118,
            [(0x36c69f8a, 0x26c1658e)] = CatalogReview.V118,
            [(0x3abdc3e1, 0x26c1658e)] = CatalogReview.V118,
            [(0x3b94c95d, 0xa983c06a)] = CatalogReview.V118,
            [(0x429a7a4d, 0xdc89d8d3)] = CatalogReview.V118,
            [(0x446cf34b, 0x26c1658e)] = CatalogReview.V118,
            [(0x4564ff7f, 0xa983c06a)] = CatalogReview.V118,
            [(0x495d31fd, 0x0b21770e)] = CatalogReview.V118,
            [(0x4b25498c, 0x463de98b)] = CatalogReview.V118,
            [(0x4c597e42, 0xa983c06a)] = CatalogReview.V118,
            [(0x4c94844c, 0x8eea59ea)] = CatalogReview.V118,
            [(0x4f9cf1bc, 0x2192a619)] = CatalogReview.V118,
            [(0x50f34fe2, 0xa983c06a)] = CatalogReview.V118,
            [(0x5577ff38, 0x8245df6b)] = CatalogReview.V118,
            [(0x55e03ba3, 0x27ddc071)] = CatalogReview.V118,
            [(0x57ce1d60, 0xaac885eb)] = CatalogReview.V118,
            [(0x5e78aaf4, 0xdc89d8d3)] = CatalogReview.V118,
            [(0x5fbc79fa, 0x38d5d51c)] = CatalogReview.V118,
            [(0x60db98ad, 0xa983c06a)] = CatalogReview.V118,
            [(0x61598ca4, 0xa983c06a)] = CatalogReview.V118,
            [(0x6396fc0b, 0x463de98b)] = CatalogReview.V118,
            [(0x65f457b2, 0x463de98b)] = CatalogReview.V118,
            [(0x6912bb29, 0x6b52107d)] = CatalogReview.V118,
            [(0x69203072, 0xa983c06a)] = CatalogReview.V118,
            [(0x70bd7cad, 0x2024024b)] = CatalogReview.V118,
            [(0x770d89fb, 0x463de98b)] = CatalogReview.V118,
            [(0x7809d48a, 0xa983c06a)] = CatalogReview.V118,
            [(0x81c32830, 0x9293375e)] = CatalogReview.V118,
            [(0x835db754, 0x463de98b)] = CatalogReview.V118,
            [(0x8862048b, 0xa983c06a)] = CatalogReview.V118,
            [(0x8a105ae5, 0x26c1658e)] = CatalogReview.V118,
            [(0x8a4ea6b7, 0xa983c06a)] = CatalogReview.V118,
            [(0x96c5e234, 0x28be22a1)] = CatalogReview.V118,
            [(0x999a50f2, 0x463de98b)] = CatalogReview.V118,
            [(0x9a263ff1, 0x26c1658e)] = CatalogReview.V118,
            [(0x9a68f592, 0x27ddc071)] = CatalogReview.V118,
            [(0xa24de136, 0x6b52107d)] = CatalogReview.V118,
            [(0xa4dcb1e2, 0xa983c06a)] = CatalogReview.V118,
            [(0xa4e2c0bb, 0x463de98b)] = CatalogReview.V118,
            [(0xa760f7c9, 0xe0fb6e64)] = CatalogReview.V118,
            [(0xa8ccea0c, 0x26c1658e)] = CatalogReview.V118,
            [(0xaeaa27ee, 0xa9dca1ad)] = CatalogReview.V118,
            [(0xb1991263, 0xa983c06a)] = CatalogReview.V118,
            [(0xb41bfb22, 0x5116c3de)] = CatalogReview.V118,
            [(0xb8199b63, 0xa983c06a)] = CatalogReview.V118,
            [(0xbb67d8f8, 0x463de98b)] = CatalogReview.V118,
            [(0xbc9f0898, 0x27ddc071)] = CatalogReview.V118,
            [(0xbcc07bb5, 0xa983c06a)] = CatalogReview.V118,
            [(0xc0d6bb27, 0x07002ffb)] = CatalogReview.V118,
            [(0xc193e848, 0xa983c06a)] = CatalogReview.V118,
            [(0xc20ec3c4, 0x463de98b)] = CatalogReview.V118,
            [(0xc3599fe0, 0x6d505465)] = CatalogReview.V118,
            [(0xc404dbbb, 0xa983c06a)] = CatalogReview.V118,
            [(0xc698850b, 0x463de98b)] = CatalogReview.V118,
            [(0xc7871883, 0xa983c06a)] = CatalogReview.V118,
            [(0xc9912f6a, 0x6fa23317)] = CatalogReview.V118,
            [(0xcc79d07f, 0x57ff2b20)] = CatalogReview.V118,
            [(0xcd00b49d, 0x2192a619)] = CatalogReview.V118,
            [(0xcd51b836, 0x6d505465)] = CatalogReview.V118,
            [(0xcd8e0459, 0xa983c06a)] = CatalogReview.V118,
            [(0xcfdfbf72, 0x463de98b)] = CatalogReview.V118,
            [(0xd04826b3, 0xc698e96e)] = CatalogReview.V118,
            [(0xd6b7cfcd, 0xa983c06a)] = CatalogReview.V118,
            [(0xd6e93275, 0x2024024b)] = CatalogReview.V118,
            [(0xd856837c, 0xaac885eb)] = CatalogReview.V118,
            [(0xd94607c0, 0x463de98b)] = CatalogReview.V118,
            [(0xdd38411c, 0xcc2e6e26)] = CatalogReview.V118,
            [(0xdd3cad4c, 0xd59e5f61)] = CatalogReview.V118,
            [(0xe12fc98b, 0x50166a57)] = CatalogReview.V118,
            [(0xe55548c8, 0xa40dde06)] = CatalogReview.V118,
            [(0xe5684fb6, 0x26c1658e)] = CatalogReview.V118,
            [(0xea8e1f30, 0x463de98b)] = CatalogReview.V118,
            [(0xefc3630e, 0x2024024b)] = CatalogReview.V118,
            [(0xefc49d2c, 0xada1ceff)] = CatalogReview.V118,
            [(0xf2ebfb37, 0x29908091)] = CatalogReview.V118,
            [(0xf7966764, 0x5ab3bee1)] = CatalogReview.V118,
            [(0xf86a57d7, 0x07002ffb)] = CatalogReview.V118,
            [(0xfb3376ba, 0xa983c06a)] = CatalogReview.V118,
            [(0xfd464385, 0x463de98b)] = CatalogReview.V118,
            [(0xfdc43638, 0xa983c06a)] = CatalogReview.V118,
            [(0xffe420e4, 0x2192a619)] = CatalogReview.V118,
        };

        private static readonly HashSet<uint> BoardSpecificDefinitionsV117 = new HashSet<uint>
        {
            0x01516734, // pps_capture_pps_rate_exceeded
            0x01677d3c, // internal_combustion_engine_control_fault
            0x017e44ed, // mxs_xpdr_fail
            0x01b8e450, // mxs_system_fail
        };

        private static readonly HashSet<uint> BoardSpecificDefinitionsV118 = new HashSet<uint>
        {
            0x01011f6d, // mecanum_rate_control_conf_invalid_yaw_rate_lim
            0x01333d19, // ackermann_rate_control_conf_invalid_max_str_ang
            0x013e5bae, // differential_att_control_conf_invalid_yaw_p
            0x014032a6, // internal_combustion_engine_running_fault
            0x014e64e0, // differential_speed_control_conf_invalid_speed_lim
            0x01516734, // pps_capture_pps_rate_exceeded
            0x01705fa6, // mecanum_rate_control_conf_invalid_rate_control
            0x0177d437, // mecanum_vel_control_conf_invalid_speed_lim
            0x017925e5, // differential_rate_control_conf_invalid_rate_control
            0x017e44ed, // mxs_xpdr_fail
            0x019e7450, // mecanum_vel_control_conf_invalid_speed_control
            0x01b8e450, // mxs_system_fail
            0x01be5165, // ackermann_speed_control_conf_invalid_speed_lim
            0x01c62c61, // mecanum_att_control_conf_invalid_yaw_p
            0x01c8ee7d, // ackermann_rate_control_conf_invalid_wheel_base
            0x01cd1673, // ackermann_rate_control_conf_invalid_max_thr_speed
            0x01eb93b3, // differential_speed_control_conf_invalid_speed_control
            0x01f92c8b, // ackermann_rate_control_conf_invalid_yaw_rate_lim
        };
    }
}
