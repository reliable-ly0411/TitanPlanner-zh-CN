namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        private static string Px4AirframeAdvisorySpeechText(MAVLink.MAV_TYPE vehicle, uint tag, string raw, byte severity)
        {
            if (severity != Px4SpeechCritical || vehicle == MAVLink.MAV_TYPE.FIXED_WING)
                return null;

            // MulticopterPositionControl is used on rotary wing and VTOL.
            switch (raw)
            {
                case "Tilt constrained to safe value\t":
                case "Land tilt has been constrained by max tilt\t":
                case "Cruise speed has been constrained by max speed\t":
                case "Manual speed has been constrained by max speed\t":
                case "Manual backward speed has been constrained by forward speed\t":
                case "Manual sideways speed has been constrained by forward speed\t":
                case "Ascent speed has been constrained by max speed\t":
                case "Descent speed has been constrained by max speed\t":
                case "Hover thrust has been constrained by min/max\t":
                    return ReviewedLiteral(raw);
            }

            if (IsPx4RotarySpeechVehicle(vehicle))
                return null;

            if (tag >= 0x010f00)
                return raw == "Quad-chute triggered\t" ? ReviewedLiteral(raw) : null;

            // The 1.14 sender includes a specific cause on the traditional route.
            switch (raw)
            {
                case "Quadchute: external command\t":
                    return ReviewedLiteral("Quad-chute triggered due to external command");
                case "Quadchute: loss of altitude during transition\t":
                    return ReviewedLiteral("Quad-chute triggered due to loss of altitude during transition");
                case "Quadchute: maximum pitch exceeded\t":
                    return ReviewedLiteral("Quad-chute triggered due to maximum pitch angle exceeded");
                case "Quadchute: maximum roll exceeded\t":
                    return ReviewedLiteral("Quad-chute triggered due to maximum roll angle exceeded");
                case "Quadchute: minimum altitude breached\t":
                    return ReviewedLiteral("Quad-chute triggered due to minimum altitude breach");
                case "Quadchute: transition timeout\t":
                    return ReviewedLiteral("Quad-chute triggered due to transition timeout");
                case "Quadchute: Uncommanded descent detected\t":
                    return ReviewedLiteral("Quad-chute triggered due to uncommanded descent detection");
                default:
                    return null;
            }
        }
    }
}
