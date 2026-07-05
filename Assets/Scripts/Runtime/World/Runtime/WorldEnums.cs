using System.Runtime.Serialization;

namespace JamUnity.World.Runtime
{
    public enum eWorldKind
    {
        [EnumMember(Value = "physical")]
        Physical = 0,

        [EnumMember(Value = "virtual")]
        Virtual = 1,
    }

    public enum eWorldTickMode
    {
        None = 0,
        Fixed = 1,
        OnDemand = 2,
    }

    public enum eWorldRoutePolicy
    {
        [EnumMember(Value = "spread_by_load")]
        SpreadByLoad = 0,
    }
}
