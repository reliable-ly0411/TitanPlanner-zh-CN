using System.Collections.Generic;

namespace MissionPlanner
{
    internal sealed partial class Px4EventCatalog
    {
        // These URI strings identify the official General manifests. Replay only reads local sidecars.
        private const string OfficialEventArchivePrefix = "https://px4-travis.s3.amazonaws.com/Firmware/";
        private static readonly Dictionary<(uint General, uint Type4), string> ExternalEventSidecars =
            new Dictionary<(uint General, uint Type4), string>
        {
            [(0x030c5cc5, 0xa91a8f96)] = OfficialEventArchivePrefix + "master/px4_fmu-v2_fixedwing/all_events.json.xz",
            [(0x03cc8cb6, 0x49fe36ca)] = OfficialEventArchivePrefix + "main/diatone_mamba-f405-mk2_default/all_events.json.xz",
            [(0x147de1d4, 0xd671bcac)] = OfficialEventArchivePrefix + "main/holybro_kakutef7_default/all_events.json.xz",
            [(0x1564635a, 0x01e794c4)] = OfficialEventArchivePrefix + "main/diatone_mamba-f405-mk2_default/all_events.json.xz",
            [(0x1856e3ac, 0xccea2825)] = OfficialEventArchivePrefix + "main/raspberrypi_pico_default/all_events.json.xz",
            [(0x1cf339e0, 0xc49611c5)] = OfficialEventArchivePrefix + "main/raspberrypi_pico_default/all_events.json.xz",
            [(0x1d70b376, 0x8486ea41)] = OfficialEventArchivePrefix + "v1.15.0/diatone_mamba-f405-mk2_default/all_events.json.xz",
            [(0x241dad3d, 0x752703b3)] = OfficialEventArchivePrefix + "main/px4_fmu-v2_multicopter/all_events.json.xz",
            [(0x29825ebf, 0x498f2808)] = OfficialEventArchivePrefix + "main/px4_fmu-v6x_zenoh/all_events.json.xz",
            [(0x2d1ad72b, 0xad9de43a)] = OfficialEventArchivePrefix + "master/ark_fmu-v6s_zenoh/all_events.json.xz",
            [(0x33590837, 0x8e66cc4e)] = OfficialEventArchivePrefix + "v1.15.0/px4_fmu-v2_default/all_events.json.xz",
            [(0x38a026d2, 0x53217bbf)] = OfficialEventArchivePrefix + "master/px4_fmu-v2_lto/all_events.json.xz",
            [(0x39b0e507, 0xb1ce233f)] = OfficialEventArchivePrefix + "v1.15.0/raspberrypi_pico_default/all_events.json.xz",
            [(0x3b3c4b94, 0x94d884c5)] = OfficialEventArchivePrefix + "v1.15.0/holybro_kakutef7_default/all_events.json.xz",
            [(0x3c31d79a, 0x49fe36ca)] = OfficialEventArchivePrefix + "main/flywoo_gn-f405_default/all_events.json.xz",
            [(0x41f79928, 0x01f456a4)] = OfficialEventArchivePrefix + "main/px4_fmu-v2_multicopter/all_events.json.xz",
            [(0x426cc7c3, 0xe02e008a)] = OfficialEventArchivePrefix + "main/holybro_kakutef7_default/all_events.json.xz",
            [(0x447eda8e, 0x01f456a4)] = OfficialEventArchivePrefix + "main/px4_fmu-v2_lto/all_events.json.xz",
            [(0x4697b7bd, 0xea513ba5)] = OfficialEventArchivePrefix + "master/px4_fmu-v6x_zenoh/all_events.json.xz",
            [(0x4dae2bf4, 0x6263c829)] = OfficialEventArchivePrefix + "main/omnibus_f4sd_icm20608g/all_events.json.xz",
            [(0x4eb68c27, 0x01f456a4)] = OfficialEventArchivePrefix + "main/px4_fmu-v2_default/all_events.json.xz",
            [(0x4f41e379, 0xbdc0bf37)] = OfficialEventArchivePrefix + "master/holybro_kakuteh7dualimu_default/all_events.json.xz",
            [(0x56a49d75, 0x8486ea41)] = OfficialEventArchivePrefix + "v1.15.0/flywoo_gn-f405_default/all_events.json.xz",
            [(0x5b96970d, 0x53217bbf)] = OfficialEventArchivePrefix + "master/px4_fmu-v2_default/all_events.json.xz",
            [(0x5d796362, 0xc7e2d009)] = OfficialEventArchivePrefix + "main/px4_fmu-v2_rover/all_events.json.xz",
            [(0x5db9b1b9, 0x881d3cdf)] = OfficialEventArchivePrefix + "main/px4_fmu-v2_fixedwing/all_events.json.xz",
            [(0x6002bc69, 0x51069a47)] = OfficialEventArchivePrefix + "master/bitcraze_crazyflie21_default/all_events.json.xz",
            [(0x698b6e76, 0xd912a9c7)] = OfficialEventArchivePrefix + "main/omnibus_f4sd_default/all_events.json.xz",
            [(0x6e40dae8, 0x53217bbf)] = OfficialEventArchivePrefix + "master/px4_fmu-v2_multicopter/all_events.json.xz",
            [(0x79031430, 0x8e66cc4e)] = OfficialEventArchivePrefix + "v1.15.0/px4_fmu-v2_multicopter/all_events.json.xz",
            [(0x7fa2ea25, 0xe02e008a)] = OfficialEventArchivePrefix + "main/bitcraze_crazyflie21_default/all_events.json.xz",
            [(0x806e5b28, 0x0b7b07a7)] = OfficialEventArchivePrefix + "master/flywoo_gn-f405_default/all_events.json.xz",
            [(0x808cf013, 0xd912a9c7)] = OfficialEventArchivePrefix + "main/omnibus_f4sd_icm20608g/all_events.json.xz",
            [(0x87ac61c7, 0xd649ce7d)] = OfficialEventArchivePrefix + "main/holybro_kakuteh7-wing_default/all_events.json.xz",
            [(0x9483907b, 0x01e794c4)] = OfficialEventArchivePrefix + "main/flywoo_gn-f405_default/all_events.json.xz",
            [(0x9707b6c6, 0x64afc1c4)] = OfficialEventArchivePrefix + "master/omnibus_f4sd_icm20608g/all_events.json.xz",
            [(0x99fcba14, 0x86bbc47a)] = OfficialEventArchivePrefix + "master/raspberrypi_pico_default/all_events.json.xz",
            [(0x9af2af7a, 0x94d884c5)] = OfficialEventArchivePrefix + "v1.15.0/bitcraze_crazyflie21_default/all_events.json.xz",
            [(0xa2d3b80c, 0x2a31f257)] = OfficialEventArchivePrefix + "v1.15.0/omnibus_f4sd_default/all_events.json.xz",
            [(0xaa38dae8, 0xb1ce233f)] = OfficialEventArchivePrefix + "v1.15.0/bitcraze_crazyflie_default/all_events.json.xz",
            [(0xaa65253c, 0x752703b3)] = OfficialEventArchivePrefix + "main/px4_fmu-v2_default/all_events.json.xz",
            [(0xab06829f, 0x96876887)] = OfficialEventArchivePrefix + "master/px4_fmu-v2_rover/all_events.json.xz",
            [(0xabba8f8e, 0x64afc1c4)] = OfficialEventArchivePrefix + "master/omnibus_f4sd_default/all_events.json.xz",
            [(0xad7a8332, 0xad9de43a)] = OfficialEventArchivePrefix + "master/ark_fmu-v6x_zenoh/all_events.json.xz",
            [(0xb3b7eeae, 0xccea2825)] = OfficialEventArchivePrefix + "main/bitcraze_crazyflie_default/all_events.json.xz",
            [(0xc4004d2d, 0x8e66cc4e)] = OfficialEventArchivePrefix + "v1.15.0/px4_fmu-v2_lto/all_events.json.xz",
            [(0xc478ed07, 0x752703b3)] = OfficialEventArchivePrefix + "main/px4_fmu-v2_lto/all_events.json.xz",
            [(0xc83f25bd, 0x51069a47)] = OfficialEventArchivePrefix + "master/holybro_kakutef7_default/all_events.json.xz",
            [(0xcbf0897e, 0xa7c03b0e)] = OfficialEventArchivePrefix + "main/holybro_kakuteh7dualimu_default/all_events.json.xz",
            [(0xcbf310c5, 0xd671bcac)] = OfficialEventArchivePrefix + "main/bitcraze_crazyflie21_default/all_events.json.xz",
            [(0xd183d812, 0xc49611c5)] = OfficialEventArchivePrefix + "main/bitcraze_crazyflie_default/all_events.json.xz",
            [(0xd3fc1abd, 0x755eae39)] = OfficialEventArchivePrefix + "master/holybro_kakuteh7-wing_default/all_events.json.xz",
            [(0xd9096943, 0x80605f7f)] = OfficialEventArchivePrefix + "v1.15.0/px4_fmu-v2_rover/all_events.json.xz",
            [(0xda281453, 0x288a2294)] = OfficialEventArchivePrefix + "main/px4_fmu-v2_rover/all_events.json.xz",
            [(0xda9fdf97, 0x86bbc47a)] = OfficialEventArchivePrefix + "master/bitcraze_crazyflie_default/all_events.json.xz",
            [(0xdfcf9dba, 0x0b7b07a7)] = OfficialEventArchivePrefix + "master/diatone_mamba-f405-mk2_default/all_events.json.xz",
            [(0xf040b986, 0xfc92264f)] = OfficialEventArchivePrefix + "main/holybro_kakuteh7-wing_default/all_events.json.xz",
            [(0xf11402b7, 0x1d4b58a0)] = OfficialEventArchivePrefix + "main/px4_fmu-v2_fixedwing/all_events.json.xz",
            [(0xfc84add4, 0x6263c829)] = OfficialEventArchivePrefix + "main/omnibus_f4sd_default/all_events.json.xz",
        };
    }
}
